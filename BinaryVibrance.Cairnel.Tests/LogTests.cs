using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What those who build a game have to tell each other, and that nobody is done before they have read it.</summary>
public sealed class LogTests
{
	private const string Fox = "taken by fox on reed, 2027-01-01 10:00:00Z";
	private const string Otter = "taken by otter on marsh, 2027-01-01 10:00:00Z";

	[Test]
	public async Task Nobody_is_done_before_they_have_read_what_was_said_since()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Say(work, new { text = "The first is over" });
		await PieceTests.Put(work, "heron", Fox);
		await PieceTests.Put(work, "toad", Otter);
		await PieceTests.Put(work, "snail", "ready");

		await Say(work, new { text = "Leave your doors out", piece = "heron", @as = "otter on marsh" });
		await Say(work, new { text = "Saves are at 4", @as = "otter on marsh" });
		await running.Close();
		await running.Open();

		// Whoever wrote it knows it
		(await TextsFor(work, "toad")).ShouldBeEmpty();
		(await TextsFor(work, "heron")).ShouldBe(["Leave your doors out", "Saves are at 4"]);
		(await PieceTests.TryState(work, "heron", "fixed in 1a2b3c")).ShouldBe(HttpStatusCode.BadRequest);
		await PieceTests.State(work, "toad", "fixed in 1a2b3c");
		var news = (await LinesOf(work, "news"))[0];
		(news.GetProperty("isOver").GetBoolean(), news.GetProperty("left")[0].GetString(), news.GetProperty("who").GetString(), news.GetProperty("isPerson").GetBoolean()).ShouldBe((false, "heron", "otter on marsh", false));

		await ReadAll(work, "heron");
		(await TextsFor(work, "heron")).ShouldBeEmpty();
		news = (await LinesOf(work, "news"))[0];
		(news.GetProperty("isOver").GetBoolean(), news.GetProperty("readBy").EnumerateArray().Any(static one => one.GetProperty("by").GetString() == "fox on reed")).ShouldBe((true, true));
		await PieceTests.State(work, "heron", "fixed in 1a2b3c");
		// Nobody builds it any more, and nobody began on this one yet
		(await work.GetAsync("pieces/heron/news")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		(await work.GetAsync("pieces/snail/news")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task Whoever_begins_on_something_is_told_all_that_goes_for_it_and_no_old_news()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await PieceTests.Put(work, "heron", "ready");
		await Say(work, new { text = "Saves are at 4" });
		await Say(work, new { text = "It is 40 wide", piece = "heron" });
		await Say(work, new { text = "It is about the toad", piece = await Named("toad") });
		var now = await Say(work, new { text = "Change no model", isForNow = true });

		(await Taken()).ShouldBe(["It is 40 wide", "Change no model"]);
		(await TextsFor(work, "heron")).ShouldBeEmpty();
		// Whoever gets it after that is somebody else
		await PieceTests.State(work, "heron", "ready");
		(await work.PutAsync($"log/{now}/over", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await Taken()).ShouldBe(["It is 40 wide"]);

		async Task<IEnumerable<string?>> Taken() => TextsIn((await (await work.PostAsJsonAsync("pieces/taken", new { folder = "fox", computer = "reed", name = "heron" })).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("told"));
		async Task<string> Named(string name)
		{
			await PieceTests.Put(work, name, "gathering");
			return name;
		}
	}

	[Test]
	public async Task Whoever_builds_something_hears_that_it_was_changed_and_what_became_of_what_it_comes_after()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await work.PutAsJsonAsync("plans/the-flood", new { was = 0, title = "The flood", text = "x", parts = (object[])[new { name = "the-dam", title = "The dam" }] })).EnsureSuccessStatusCode();
		await PieceTests.Settle(running, "the-flood/the-dam", "It breaks.");
		await PieceTests.Put(work, "pictures", "fixed in 1a2b3c");
		await PieceTests.Put(work, "dam", "ready", "Parts: the-flood/the-dam\nAfter: pictures");
		(await PieceTests.Take(work)).ShouldBe("dam");
		(await TextsFor(work, "dam")).ShouldBeEmpty();

		await PieceTests.Settle(running, "the-flood/the-dam", "It only leaks.");
		await PieceTests.Put(work, "pictures", "ready", "\n**Sent back:** The dam is upside down\n");
		var told = (await TextsFor(work, "dam")).ToList();
		told[0].ShouldStartWith("the-flood/the-dam, which it builds, was changed by decision ");
		told[1].ShouldBe("pictures, which it comes after, was sent back: The dam is upside down");
		(await PieceTests.TryState(work, "dam", "fixed in 1a2b3c")).ShouldBe(HttpStatusCode.BadRequest);
		await ReadAll(work, "dam");
		await PieceTests.State(work, "dam", "fixed in 1a2b3c");
	}

	[Test]
	[Timeout(30_000)]
	public async Task Several_take_tell_read_and_finish_at_once_and_nobody_waits_for_ever(CancellationToken over)
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		const int Each = 6;
		string[] who = ["fox", "otter", "toad"];
		for (var i = 0; i < who.Length * Each; i++)
			await PieceTests.Put(work, $"piece-{i}", "ready", $"Alone: file-{i % 4}");

		await Task.WhenAll(who.Select(Build));

		(await work.GetFromJsonAsync<JsonElement[]>("groups", over))!.Count(static group => group.GetProperty("text").GetString()!.StartsWith("State: fixed", StringComparison.Ordinal)).ShouldBe(who.Length * Each);

		async Task Build(string folder)
		{
			for (var done = 0; done < Each;)
			{
				if (await PieceTests.Take(work, folder: folder) is not { } piece)
				{
					await Task.Delay(5, over);
					continue;
				}
				(await work.PostAsJsonAsync("log", new { text = $"{piece} is begun", @as = $"{folder} on reed" }, over)).EnsureSuccessStatusCode();
				while (await PieceTests.TryState(work, piece, "fixed in 1a2b3c") != HttpStatusCode.OK)
					await ReadAll(work, piece);
				done++;
			}
		}
	}

	[Test]
	public async Task Only_whoever_runs_the_game_has_nothing_but_fixes_be_given_out()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		await running.Join("snail", "dora", "sort");
		using var emil = await running.SignedIn("emil");
		using var dora = await running.SignedIn("dora");
		using var work = running.Caller("work");
		(await work.PutAsJsonAsync("plans/the-flood", new { was = 0, title = "The flood", text = "x", parts = (object[])[new { name = "the-dam", title = "The dam" }] })).EnsureSuccessStatusCode();
		await PieceTests.Settle(running, "the-flood/the-dam", "It breaks.");
		await PieceTests.Put(work, "dam", "ready", "Parts: the-flood/the-dam");
		await PieceTests.Put(work, "heron", "ready");
		await PieceTests.Put(work, "toad", Otter);

		(await emil.PutAsJsonAsync("games/snail/log/only-fixes", new { isOn = true })).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await emil.PutAsJsonAsync("games/snail/log/only-fixes", new { isOn = true })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await PieceTests.Take(work)).ShouldBe("heron");
		(await PieceTests.Take(work)).ShouldBeNull();
		var told = (await work.GetFromJsonAsync<JsonElement[]>("pieces/toad/news"))!.ShouldHaveSingleItem();
		(told.GetProperty("is").GetString(), told.GetProperty("isOwners").GetBoolean(), told.GetProperty("who").GetString()).ShouldBe(("onlyFixes", true, "emil"));

		var id = (await LinesOf(work, "onlyFixes"))[0].GetProperty("id").GetInt32();
		(await work.PutAsync($"log/{id}/over", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await dora.PutAsync($"games/snail/log/{id}/over", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await emil.PutAsJsonAsync("games/snail/log/only-fixes", new { isOn = false })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await TextsFor(work, "toad")).ShouldBeEmpty();
		(await PieceTests.Take(work)).ShouldBe("dam");
	}

	[Test]
	public async Task What_goes_for_everybody_is_never_lost_from_sight_and_is_over_at_once()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		await PieceTests.Put(work, "dam", Otter);
		await PieceTests.Put(work, "toad", Otter);
		await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => emil.PutAsJsonAsync("games/snail/log/only-fixes", new { isOn = true })));
		foreach (var (text, piece) in ((string, string)[])[("It is wide", "dam"), ("It is small", "toad")])
			(await work.PostAsJsonAsync("log", new { text, piece })).EnsureSuccessStatusCode();

		var newest = (await work.GetFromJsonAsync<JsonElement[]>("log?most=1"))!;
		newest.Select(static line => line.GetProperty("is").GetString()).ShouldBe(["piece", "onlyFixes"]);
		(await work.GetFromJsonAsync<JsonElement[]>("log?piece=dam&most=1"))![0].GetProperty("text").GetString().ShouldBe("It is wide");

		(await emil.PutAsJsonAsync("games/snail/log/only-fixes", new { isOn = false })).EnsureSuccessStatusCode();
		(await work.GetFromJsonAsync<JsonElement[]>("log?most=1"))!.Length.ShouldBe(1);
	}

	[Test]
	public async Task Whoever_has_it_from_somebody_else_has_read_nothing_of_it_yet()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await PieceTests.Put(work, "dam", Otter);
		(await work.PostAsJsonAsync("log", new { text = "It is wide", piece = "dam" })).EnsureSuccessStatusCode();
		await ReadAll(work, "dam");
		(await TextsFor(work, "dam")).ShouldBeEmpty();

		await PieceTests.State(work, "dam", "taken by newt on marsh, 2027-01-01 10:00:00Z");

		(await TextsFor(work, "dam")).ShouldBe(["It is wide"]);
	}

	[Test]
	public async Task What_somebody_said_is_taken_back_by_them_or_by_somebody_who_has_signed_in()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "dora", "sort");
		using var dora = await running.SignedIn("dora");
		using var work = running.Caller("work");
		using var other = running.WithKey(await running.KeyWith("read", "group"));
		var (theirs, hers) = (await Say(work, new { text = "Change no model", isForNow = true }), await Say(dora, new { text = "Play it first", isForNow = true }, "games/snail/"));

		(await other.PutAsync($"log/{theirs}/over", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await other.PutAsync($"log/{hers}/over", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await dora.PutAsync($"games/snail/log/{theirs}/over", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await dora.PutAsync($"games/snail/log/99/over", null)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		var line = (await LinesOf(work, "now")).Single(one => one.GetProperty("id").GetInt32() == hers);
		// She sorts, and doesn't run the game
		(line.GetProperty("who").GetString(), line.GetProperty("isPerson").GetBoolean(), line.GetProperty("isOwners").GetBoolean()).ShouldBe(("dora", true, false));
	}

	[Test]
	public async Task The_log_says_by_itself_how_far_each_piece_got()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await PieceTests.Put(work, "heron", "gathering");
		await PieceTests.State(work, "heron", "ready");
		await PieceTests.Take(work);
		await PieceTests.State(work, "heron", "fixed in 1a2b3c");
		await PieceTests.Put(work, "heron", "ready", "\n## What was done\n- **1001**: It wades\n\n**Sent back:** It still\nhas a hat\n- **1001**: No hat");
		await PieceTests.Take(work);
		await PieceTests.State(work, "heron", "ready");
		await PieceTests.Take(work);
		await PieceTests.State(work, "heron", "fixed in 4d5e6f");
		(await work.PutAsJsonAsync($"groups/heron/closed?was={(await PieceTests.Group(work, "heron")).Version}", new { text = "It wades again" })).EnsureSuccessStatusCode();
		await PieceTests.Settle(running, "the-pond", "It is deep.");

		var log = (await work.GetFromJsonAsync<JsonElement[]>("log"))!;
		log.Select(static line => line.GetProperty("is").GetString()).ShouldBe(["agreed", "checked", "in", "taken", "givenUp", "taken", "back", "in", "taken"]);
		log[1].GetProperty("text").GetString().ShouldBe("It wades again");
		(log[2].GetProperty("commit").GetString(), log[2].GetProperty("computer").GetString()).ShouldBe(("4d5e6f", "reed"));
		// Giving it back isn't sending it back once more
		log[4].TryGetProperty("text", out _).ShouldBeFalse();
		log[6].GetProperty("text").GetString().ShouldBe("It still\nhas a hat");
		(await work.GetFromJsonAsync<JsonElement[]>("log?most=2"))!.Length.ShouldBe(2);
	}

	[Test]
	public async Task A_program_that_goes_astray_leaves_room_for_everybody_else()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		for (var i = 0; i < 30; i++)
			await Say(work, new { text = $"Nobody does {i}", isForNow = true });
		(await work.PostAsJsonAsync("log", new { text = "Nor this", isForNow = true })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Say(emil, new { text = "Stop that", isForNow = true }, "games/snail/");

		foreach (var amiss in (object[])[new { text = " " }, new { text = new string('x', 4001) }, new { text = "x", piece = "nothing" }, new { text = "x", piece = "heron", isForNow = true }, new { text = "x", @as = new string('x', 200) }])
			(await work.PostAsJsonAsync("log", amiss)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	private static async Task<int> Say(HttpClient who, object what, string below = "")
	{
		using var answer = await who.PostAsJsonAsync($"{below}log", what);
		answer.StatusCode.ShouldBe(HttpStatusCode.Created, await answer.Content.ReadAsStringAsync());
		return (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
	}

	private static async Task<IEnumerable<string?>> TextsFor(HttpClient work, string piece) => TextsIn(await work.GetFromJsonAsync<JsonElement>($"pieces/{piece}/news"));

	private static List<string?> TextsIn(JsonElement told) => [.. told.EnumerateArray().Select(static one => one.GetProperty("text").GetString())];

	private static async Task ReadAll(HttpClient work, string piece) =>
		(await work.PutAsJsonAsync($"pieces/{piece}/news", new { read = (await work.GetFromJsonAsync<JsonElement[]>($"pieces/{piece}/news"))!.Select(static one => one.GetProperty("id").GetString()) })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

	private static async Task<JsonElement[]> LinesOf(HttpClient work, string sort) => [.. (await work.GetFromJsonAsync<JsonElement[]>("log"))!.Where(line => line.GetProperty("is").GetString() == sort)];
}
