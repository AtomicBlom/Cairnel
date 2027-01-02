using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What is too big to be agreed at once: a plan, and a yes to each of its parts by itself.</summary>
public sealed class PlanTests
{
	private static readonly byte[] Picture = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

	[Test]
	public async Task Each_part_is_agreed_by_itself_and_none_is_among_what_is_settled()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam", "the-heron");
		var number = await Suggest(work, ("the-flood/the-dam", "The dam breaks.", 0, "The dam"), ("the-pond", "It is deep.", 0, "The pond"));
		(await Steps(work)).ShouldBe([("the-flood/the-dam", "asked"), ("the-flood/the-heron", "toWrite")]);

		await Yes(ours, number);
		await running.Close();
		await running.Open();

		(await Steps(work)).ShouldBe([("the-flood/the-dam", "agreed"), ("the-flood/the-heron", "toWrite")]);
		(await Part(work, 0)).GetProperty("page").GetProperty("text").GetString().ShouldBe("The dam breaks.");
		(await work.GetFromJsonAsync<JsonElement[]>("settled"))!.Select(static page => page.GetProperty("name").GetString()).ShouldBe(["the-pond"]);
		var decision = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.ShouldHaveSingleItem().GetProperty("number").GetInt32();
		(await work.PutAsJsonAsync($"decisions/{decision}/built", new { text = "abc" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Steps(work))[0].Step.ShouldBe("built");
	}

	[Test]
	public async Task A_part_that_rests_on_something_says_so_once_that_has_changed()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam", "the-heron");
		await Yes(ours, await Suggest(work, ("the-pond", "It is deep.", 0, "The pond")));
		await Yes(ours, await Suggest(work, "The heron", [new { name = "the-flood/the-dam", title = "The dam", text = "The dam breaks.", goesBy = (string[])["the-pond"] }]));
		var was = (await work.GetFromJsonAsync<JsonElement>("settled/the-pond")).GetProperty("version").GetInt32();
		await Yes(ours, await Suggest(work, ("the-pond", "It is shallow.", was, null)));

		var last = (await Part(work, 0)).GetProperty("page").GetProperty("toCheck").EnumerateArray().Select(static one => one.GetInt32()).ShouldHaveSingleItem();
		(await work.PutAsJsonAsync("plans/the-flood/parts/the-dam/checked", new { until = last })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Part(work, 0)).GetProperty("page").TryGetProperty("toCheck", out _).ShouldBeFalse();
		// A page that stays can't rest on something that goes
		(await Try(work, "x", [new { name = "the-toad", title = "The toad", text = "It jumps.", goesBy = (string[])["the-flood/the-dam"] }])).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task Nothing_is_suggested_or_agreed_for_a_part_that_no_plan_has()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		object[] dam = [new { name = "the-flood/the-dam", title = "The dam", text = "The dam breaks." }];
		(await Try(work, "x", dam)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Begin(work, "the-heron");
		(await Try(work, "x", dam)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Put(work, new { was = 1, parts = Parts("the-dam") })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Try(work, "x", dam)).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task A_part_that_is_asked_about_or_agreed_is_taken_out_by_nobody()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam", "the-heron");
		var number = await Suggest(work, ("the-flood/the-dam", "The dam breaks.", 0, "The dam"));
		var without = new { was = 1, parts = Parts("the-heron") };

		(await Put(work, without)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync("plans/the-flood")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Yes(ours, number);
		(await Put(work, without)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync("plans/the-flood")).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		var was = (await Part(work, 0)).GetProperty("page").GetProperty("version").GetInt32();
		await Yes(ours, await Suggest(work, ("the-flood/the-dam", "", was, null)));
		(await Put(work, without)).StatusCode.ShouldBe(HttpStatusCode.OK);
		// How it came to that is still there
		(await work.DeleteAsync("plans/the-flood")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Length.ShouldBe(2);
	}

	[Test]
	public async Task Two_that_change_a_plan_at_once_dont_undo_what_the_other_does()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Begin(work, "the-dam");
		(await Put(work, new { was = 1, parts = Parts("the-dam", "the-heron") })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Put(work, new { was = 1, parts = Parts("the-dam", "the-toad") })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Steps(work)).Select(static one => one.Name).ShouldBe(["the-flood/the-dam", "the-flood/the-heron"]);
	}

	[Test]
	public async Task A_program_closes_a_plan_only_once_all_of_it_is_in_the_game()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		await Begin(work, "the-dam");
		var number = await Suggest(work, ("the-flood/the-dam", "The dam breaks.", 0, "The dam"));
		var why = new { text = "It is all there." };
		(await emil.PutAsJsonAsync("games/snail/plans/the-flood/closed", why)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Yes(ours, number);
		(await work.PutAsJsonAsync("plans/the-flood/closed", why)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		var decision = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Single().GetProperty("number").GetInt32();
		await work.PutAsJsonAsync($"decisions/{decision}/built", new { text = "abc" });

		(await work.PutAsJsonAsync("plans/the-flood/closed", why)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Put(work, new { was = 2, title = "Another" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Try(work, "x", [new { name = "the-flood/the-dam", text = "It holds.", was = decision }])).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync("plans/the-flood/closed")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Try(work, "x", [new { name = "the-flood/the-dam", text = "It holds.", was = decision }])).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task A_part_isnt_in_the_game_while_something_still_has_to_be_taken_out_of_it()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam");
		await Yes(ours, await Suggest(work, ("the-flood/the-dam", "The dam breaks. The heron flees.", 0, "The dam")));
		var first = await Newest();
		await work.PutAsJsonAsync($"decisions/{first}/built", new { text = "abc" });
		(await Steps(work)).ShouldBe([("the-flood/the-dam", "built")]);

		await Yes(ours, await Suggest(work, ("the-flood/the-dam", "The dam breaks.", first, null)));
		(await Steps(work)).ShouldBe([("the-flood/the-dam", "agreed")]);
		(await work.PutAsJsonAsync("plans/the-flood/closed", new { text = "Done" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await work.PutAsJsonAsync($"decisions/{await Newest()}/built", new { text = "def" });
		(await Steps(work)).ShouldBe([("the-flood/the-dam", "built")]);

		async Task<int> Newest() => (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Max(static one => one.GetProperty("number").GetInt32());
	}

	[Test]
	public async Task A_plan_without_parts_is_closed_by_no_program()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Begin(work);
		(await work.PutAsJsonAsync("plans/the-flood/closed", new { text = "Done" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task What_is_said_of_a_picture_isnt_torn_apart()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam");
		var picture = $"![The dam. It breaks!](picture:{HashOf(Picture)})";
		await Yes(ours, await Suggest(work, ("the-flood/the-dam", $"It is old. {picture} The heron flees.", 0, "The dam")));
		(await Part(work, 0)).GetProperty("page").GetProperty("parts").EnumerateArray().Select(static part => part.GetProperty("text").GetString()).ShouldBe(["It is old. ", $"{picture} The heron flees."]);
	}

	[Test]
	public async Task What_cant_be_shown_as_a_difference_is_said_to_have_changed()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam", "the-heron");
		await Yes(ours, await Suggest(work, ("the-flood/the-heron", "It flees.", 0, "The heron")));
		var number = await Suggest(work, ("the-flood/the-dam", "The dam breaks.", 0, "The dam"));
		await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "talk", text = "Why?" });
		(await Better(1, "Because.", null)).ShouldBeFalse();
		(await Better(2, "Because.", ["the-flood/the-heron"])).ShouldBeTrue();
		// They still haven't seen that
		(await Better(3, "Because of that.", ["the-flood/the-heron"])).ShouldBeTrue();

		async Task<bool> Better(int version, string text, string[]? goesBy)
		{
			(await work.PutAsJsonAsync($"questions/{number}/suggestions/1", new { title = "So", text, version, settles = new { pages = (object[])[new { name = "the-flood/the-dam", title = "The dam", text = "The dam breaks.", goesBy }] } })).StatusCode.ShouldBe(HttpStatusCode.OK);
			return (await work.GetFromJsonAsync<JsonElement>($"questions/{number}")).GetProperty("suggestions")[0].GetProperty("before").GetProperty("isMore").GetBoolean();
		}
	}

	[Test]
	public async Task What_comes_back_after_it_was_talked_about_says_what_is_new()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		await Begin(work, "the-dam");
		var number = await Suggest(work, ("the-flood/the-dam", "The dam breaks. The heron flees.", 0, "The dam"));
		await Better(1, "The dam bursts. The heron flees.");
		(await Before()).ShouldBeNull();

		(await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 2, says = "talk", text = "And the toad?" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		await Better(2, "The dam bursts. The heron flees. The toad swims.");
		(await Before()).ShouldBe("2: +The toad swims.");
		// They still only know what they answered
		await Better(3, "The dam bursts. The heron sinks. The toad swims.");
		(await Before()).ShouldBe("2: -The heron flees. +The heron sinks. +The toad swims.");
		await Better(4, "The dam bursts. The heron flees.");
		(await Before()).ShouldBe("2:");

		async Task Better(int version, string text) => (await work.PutAsJsonAsync($"questions/{number}/suggestions/1", new { title = "So", text = "Because", version, settles = new { pages = (object[])[new { name = "the-flood/the-dam", title = "The dam", text }] } })).StatusCode.ShouldBe(HttpStatusCode.OK);

		async Task<string?> Before() => (await work.GetFromJsonAsync<JsonElement>($"questions/{number}")).GetProperty("suggestions")[0].TryGetProperty("before", out var before)
			? $"{before.GetProperty("version").GetInt32()}:{(before.TryGetProperty("pages", out var pages) ? string.Concat(pages[0].GetProperty("parts").EnumerateArray().Where(static part => part.GetProperty("is").GetString() != "stays").Select(static part => $" {(part.GetProperty("is").GetString() == "goes" ? '-' : '+')}{part.GetProperty("text").GetString()!.Trim()}")) : "")}" : null;
	}

	[Test]
	public async Task A_picture_is_kept_under_its_hash_and_nothing_else_is()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		var hash = HashOf(Picture);

		(await work.PutAsync($"pictures/{hash}", new ByteArrayContent(Picture))).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await work.PutAsync($"pictures/{hash}", new ByteArrayContent(Picture))).StatusCode.ShouldBe(HttpStatusCode.Created);
		using var there = await work.GetAsync($"pictures/{hash}");
		(there.Content.Headers.ContentType?.MediaType, Convert.ToHexStringLower(await there.Content.ReadAsByteArrayAsync())).ShouldBe(("image/png", Convert.ToHexStringLower(Picture)));

		(await work.PutAsync($"pictures/{HashOf([1])}", new ByteArrayContent(Picture))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		var page = "<html><script>"u8.ToArray();
		(await work.PutAsync($"pictures/{HashOf(page)}", new ByteArrayContent(page))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await work.PutAsync("pictures/..%2Fgame.json", new ByteArrayContent(Picture))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		Directory.GetFiles(running.InGame("pictures")).ShouldHaveSingleItem();
	}

	[Test]
	public async Task Once_there_is_no_room_the_old_pictures_go_that_nothing_shows()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var owner = running.Caller("owner");
		await owner.PutAsJsonAsync("games/snail", new { title = "Snail", room = new { pictures = 1 } });
		byte[] Large(byte which) => [.. Picture, .. Enumerable.Repeat(which, 400_000)];
		var (shown, old) = (Large(1), Large(2));
		foreach (var picture in (byte[][])[shown, old])
		{
			(await Send(picture)).ShouldBe(HttpStatusCode.Created);
			File.SetLastWriteTimeUtc(running.InGame("pictures", HashOf(picture)), DateTime.UtcNow.AddDays(-40));
		}
		await work.PostAsJsonAsync("questions", new { title = "This?", text = $"![The pond](picture:{HashOf(shown)})" });

		(await Send(Large(3))).ShouldBe(HttpStatusCode.Created);
		(await work.GetAsync($"pictures/{HashOf(old)}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		(await work.GetAsync($"pictures/{HashOf(shown)}")).StatusCode.ShouldBe(HttpStatusCode.OK);
		// The last one is too new to go, and what is there already needs no room
		(await Send(Large(4))).ShouldBe(HttpStatusCode.InsufficientStorage);
		(await Send(shown)).ShouldBe(HttpStatusCode.Created);

		async Task<HttpStatusCode> Send(byte[] picture) => (await work.PutAsync($"pictures/{HashOf(picture)}", new ByteArrayContent(picture))).StatusCode;
	}

	private static string HashOf(byte[] what) => Convert.ToHexStringLower(SHA256.HashData(what));

	private static object[] Parts(params string[] names) => [.. names.Select(static name => new { name, title = $"Of {name}" })];

	private static Task<HttpResponseMessage> Put(HttpClient work, object what) => work.PutAsJsonAsync("plans/the-flood", what);

	private static async Task Begin(HttpClient work, params string[] parts) => (await Put(work, new { title = "The flood", text = "The pond runs over.", parts = Parts(parts) })).StatusCode.ShouldBe(HttpStatusCode.Created);

	private static async Task<List<(string Name, string Step)>> Steps(HttpClient work) => [.. (await work.GetFromJsonAsync<JsonElement[]>("plans"))!.ShouldHaveSingleItem().GetProperty("parts").EnumerateArray().Select(static part => (part.GetProperty("name").GetString()!, part.GetProperty("step").GetString()!))];

	private static async Task<JsonElement> Part(HttpClient work, int at) => (await work.GetFromJsonAsync<JsonElement>("plans/the-flood")).GetProperty("parts")[at];

	private static Task<int> Suggest(HttpClient work, params (string Name, string Text, int Was, string? Title)[] pages) => Suggest(work, "So?", [.. pages.Select(static page => new { name = page.Name, text = page.Text, was = page.Was, title = page.Title })]);

	private static async Task<int> Suggest(HttpClient work, string title, object[] pages)
	{
		using var answer = await Try(work, title, pages);
		answer.StatusCode.ShouldBe(HttpStatusCode.Created, await answer.Content.ReadAsStringAsync());
		return int.Parse(answer.RequestMessage!.RequestUri!.Segments[^2].Trim('/'));
	}

	private static async Task<HttpResponseMessage> Try(HttpClient work, string title, object[] pages)
	{
		var number = (await (await work.PostAsJsonAsync("questions", new { title, text = "x" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("number").GetInt32();
		return await work.PostAsJsonAsync($"questions/{number}/suggestions", new { title = "So", text = "Because", settles = new { pages } });
	}

	private static async Task Yes(HttpClient ours, int number) => (await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.OK);
}
