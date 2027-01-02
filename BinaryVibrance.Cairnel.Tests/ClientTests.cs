using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Client;
using BinaryVibrance.Cairnel.Client.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>The package for games, from a game to the server and away again.</summary>
public sealed class ClientTests
{
	[Test]
	public async Task Everything_that_a_game_can_say_fits_the_example()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		string session, replay;
		// All of it is to be there once the game is closed, however busy the computer is
		await using (var cairnel = running.Play(new CairnelOptions { LastWords = TimeSpan.FromMinutes(1) }))
		{
			cairnel.Consent.Answer(true);
			cairnel.Session.Begin(new Dictionary<string, FieldValue> { ["slowly"] = false, ["played-with"] = "touch" }).ShouldBeTrue();
			session = cairnel.Session.Session.ShouldNotBeNull();
			var (run, made) = (Id.New(), Id.New());
			replay = cairnel.Session.AddRecording("a replay"u8).ShouldNotBeNull();
			GameEvent[] happened =
			[
				GameEvent.Began(0, run, RunMap.Named("garden")),
				GameEvent.At(4.5, new Place("wall", 3.5, 1, 0.5)),
				GameEvent.Reached(9.2, "letter", "for-the-toad", new Place("wall", 12, 3)),
				GameEvent.Changed(20, new Dictionary<string, FieldValue> { ["slowly"] = true }),
				new("fight", 61.8) { Place = new Place("pond"), Player = 2, Run = run, ["foe"] = "heron", ["outcome"] = "won", ["seconds"] = 17.5, ["carrying"] = (string[])["for-the-toad", "for-the-moon"] },
				GameEvent.Began(70, made, RunMap.Made(new Dictionary<string, FieldValue> { ["seed"] = 4711 }, "2", "ab12")),
				GameEvent.At(71, new Place("deck-3")),
				new("ended", 90) { Run = made, ["how"] = "finished", ["delivered"] = 1, ["replay"] = replay },
				GameEvent.Ended(91, run, "left"),
			];
			foreach (var one in happened)
				cairnel.Session.Add(one).ShouldBeTrue();
		}

		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside")).GetProperty("aside").EnumerateArray().ShouldBeEmpty();
		(await running.Lines(session)).Length.ShouldBe(10);
		(await reader.GetByteArrayAsync($"sessions/1/recordings/{replay}")).ShouldBe("a replay"u8.ToArray());
		running.Left().ShouldBeEmpty();
	}

	[Test]
	public async Task What_could_not_be_sent_is_sent_by_the_next_run_without_a_line_lost_or_sent_twice()
	{
		await using var running = await Running.Start();
		string session;
		using (var cairnel = running.Play())
		{
			session = Begin(cairnel);
			await Waiting.Until(async () => (await running.Lines(session)).Length == 1);
			await running.Close();
			for (var i = 0; i < 5000; i++)
				cairnel.Session.Add(new GameEvent($"away-{i}", i));
		}
		running.Left().ShouldHaveSingleItem();

		await running.Open();
		using (running.Play())
			await Waiting.Until(() => running.Left().Length == 0);

		(await running.Lines(session)).Skip(1).Select(NameIn).ShouldBe(Enumerable.Range(0, 5000).Select(static i => $"away-{i}"));
	}

	[Test]
	public async Task A_server_that_never_answers_keeps_nothing_from_the_disk_and_the_game_from_closing_only_a_moment()
	{
		await using var running = await Running.Start();
		var isAsked = new TaskCompletionSource();
		await using var slow = await Answering(async context =>
		{
			isAsked.TrySetResult();
			await Task.Delay(Timeout.Infinite, context.RequestAborted);
		});
		var cairnel = running.PlayAt(new Uri(slow.Urls.Single()));
		Begin(cairnel);
		await isAsked.Task;

		cairnel.Session.Add(new GameEvent("before-it-crashed", 1));
		await Waiting.Until(() => NamesOnDisk(running).Contains("before-it-crashed"));
		cairnel.Session.Add(new GameEvent("the-last-of-it", 2));
		var closing = Stopwatch.StartNew();
		cairnel.Dispose();

		closing.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(8));
		NamesOnDisk(running).ShouldBe(["before-it-crashed", "the-last-of-it"]);
	}

	[Test]
	public async Task What_something_else_answers_for_the_server_is_no_answer_and_everything_stays_here()
	{
		await using var running = await Running.Start();
		var asked = 0;
		await using var hotel = await Answering(context =>
		{
			Interlocked.Increment(ref asked);
			return context.Response.WriteAsync("<html>Sign in to the hotel's network</html>");
		});
		await using (var cairnel = running.PlayAt(new Uri(hotel.Urls.Single())))
		{
			Begin(cairnel);
			cairnel.Session.AddRecording("a replay"u8).ShouldNotBeNull();
			var bug = cairnel.Bugs.Send("The heron is stuck");
			await Waiting.Until(() => bug.State == BugState.Waiting && Volatile.Read(ref asked) > 2);
		}
		running.Left().Length.ShouldBe(3);

		await using (running.Play())
			await Waiting.Until(() => running.Left().Length == 0);
		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<JsonElement[]>("bugs"))!.ShouldHaveSingleItem();
		Directory.EnumerateFiles(running.InGame("recordings")).ShouldHaveSingleItem();
	}

	[Test]
	public async Task A_recording_that_is_there_before_the_first_line_of_its_session_is_sent_again()
	{
		await using var running = await Running.Start();
		var asked = 0;
		// As the server answers while it has no such session
		await using var without = await Answering(context =>
		{
			Interlocked.Increment(ref asked);
			context.Response.StatusCode = StatusCodes.Status409Conflict;
			return Task.CompletedTask;
		});
		var slowly = new CairnelOptions { Keep = TimeSpan.FromHours(1), Send = TimeSpan.FromMilliseconds(20), LastWords = TimeSpan.Zero };
		await using (var cairnel = running.PlayAt(new Uri(without.Urls.Single()), slowly))
		{
			Begin(cairnel);
			cairnel.Session.AddRecording("a replay"u8).ShouldNotBeNull();
			await Waiting.Until(() => Volatile.Read(ref asked) > 2);
		}
		running.Left().Length.ShouldBe(2);

		await using (running.Play())
			await Waiting.Until(() => running.Left().Length == 0);
		Directory.EnumerateFiles(running.InGame("recordings")).ShouldHaveSingleItem();
	}

	[Test]
	public async Task Nothing_is_recorded_before_a_yes_or_after_a_no_and_what_was_left_goes_nowhere()
	{
		await using var running = await Running.Start();
		await running.Close();
		await using var cairnel = running.Play();
		cairnel.Consent.IsGiven.ShouldBeNull();
		cairnel.Session.Begin().ShouldBeFalse();
		cairnel.Session.Add(new GameEvent("at", 1)).ShouldBeFalse();
		cairnel.Session.AddRecording("a replay"u8).ShouldBeNull();
		running.Left().ShouldBeEmpty();

		Begin(cairnel);
		cairnel.Session.AddRecording("a replay"u8).ShouldNotBeNull();
		running.Left().Length.ShouldBe(2);
		cairnel.Consent.Answer(false);

		cairnel.Session.Session.ShouldBeNull();
		await Waiting.Until(() => running.Left().Length == 0);
		cairnel.Consent.Answer(true);
		await running.Open();
		await Waiting.Awhile();
		(await running.Sessions()).ShouldBeEmpty();
	}

	[Test]
	public async Task What_they_answered_is_known_the_next_time_until_there_is_more_to_agree_to()
	{
		await using var running = await Running.Start();
		await using (var cairnel = running.Play())
			cairnel.Consent.Answer(true);
		await using (var cairnel = running.Play())
			cairnel.Consent.IsGiven.ShouldBe(true);
		await using (var cairnel = running.Play(new CairnelOptions { Terms = 2 }))
		{
			cairnel.Consent.IsGiven.ShouldBeNull();
			cairnel.Consent.Answer(false);
		}
		await using (var cairnel = running.Play(new CairnelOptions { Terms = 3 }))
			cairnel.Consent.IsGiven.ShouldBe(false);
	}

	[Test]
	public async Task Everything_that_was_sent_can_be_deleted_even_if_the_server_is_away_just_then()
	{
		await using var running = await Running.Start();
		await using var cairnel = running.Play();
		for (var i = 0; i < 2; i++)
		{
			Begin(cairnel);
			cairnel.Session.End();
		}
		await Waiting.Until(async () => (await running.Sessions()).Length == 2);
		var player = (await running.Sessions())[0].Player;
		await running.Close();

		cairnel.Consent.DeleteEverything();
		(cairnel.Consent.IsGiven, cairnel.Consent.HasSent).ShouldBe((false, false));
		var session = Begin(cairnel);
		await running.Open();

		await Waiting.Until(async () => await running.Sessions() is [{ Session: var only }] && only == session);
		(await running.Sessions())[0].Player.ShouldNotBe(player);
	}

	[Test]
	public async Task A_bug_report_names_the_session_only_if_one_is_recorded()
	{
		await using var running = await Running.Start();
		await using var cairnel = running.Play();

		var without = cairnel.Bugs.Send("The heron is stuck", new Dictionary<string, string> { ["Where"] = "The Pond" }, new Place("pond", 9, 2), time: 61.8, files: new BugFile("my screen.png", Some.Png));
		await Waiting.Until(() => without.State == BugState.Sent);
		var session = Begin(cairnel);
		var with = cairnel.Bugs.Crashed("NullReferenceException", place: new Place("wall", 3.5), time: 12.25);
		await Waiting.Until(() => with.State == BugState.Sent);

		(without.Number, with.Number).ShouldBe(("1001", "1002"));
		using var reader = running.Caller("read");
		var (first, second) = (await Bug(1001), await Bug(1002));
		first.TryGetProperty("session", out _).ShouldBeFalse();
		// Without a session it would only be the time of nothing
		first.TryGetProperty("time", out _).ShouldBeFalse();
		(first.GetProperty("piece").GetString(), first.GetProperty("x").GetDouble(), first.GetProperty("y").GetDouble()).ShouldBe(("pond", 9, 2));
		(second.GetProperty("piece").GetString(), second.GetProperty("x").GetDouble(), second.GetProperty("time").GetDouble()).ShouldBe(("wall", 3.5, 12.25));
		first.GetProperty("about").GetProperty("Where").GetString().ShouldBe("The Pond");
		(await reader.GetByteArrayAsync("bugs/1001/files/1")).ShouldBe(Some.Png);
		(second.GetProperty("session").GetString(), second.GetProperty("isCrash").GetBoolean()).ShouldBe((session, true));

		async Task<JsonElement> Bug(int number) => (await reader.GetFromJsonAsync<JsonElement>($"bugs/{number}")).GetProperty("bug");
	}

	[Test]
	public async Task What_the_player_drew_goes_beside_the_picture()
	{
		await using var running = await Running.Start();
		await using var cairnel = running.Play();

		var bug = cairnel.Bugs.Send("", marks: [new Mark(MarkShape.Box, 10, 20, 300.5, 200, "He stands in the wall"), new Mark(MarkShape.Arrow, 400, 30, 300, 90)], files: new BugFile("screen.png", Some.Png));
		await Waiting.Until(() => bug.State == BugState.Sent);

		using var reader = running.Caller("read");
		var marks = (await reader.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("bug").GetProperty("marks").EnumerateArray().ToList();
		marks.ConvertAll(static mark => mark.GetProperty("shape").GetString()).ShouldBe(["box", "arrow"]);
		(marks[0].GetProperty("x").GetDouble(), marks[0].GetProperty("toX").GetDouble(), marks[0].GetProperty("text").GetString()).ShouldBe((10, 300.5, "He stands in the wall"));
		(await reader.GetByteArrayAsync("bugs/1001/files/1")).ShouldBe(Some.Png);
	}

	[Test]
	public async Task A_bug_report_from_before_keeps_its_date_and_version_and_is_of_no_session()
	{
		await using var running = await Running.Start();
		await using var cairnel = running.Play();
		Begin(cairnel);
		var made = new DateTimeOffset(2026, 12, 24, 18, 0, 0, TimeSpan.Zero);
		Should.Throw<ArgumentException>(() => cairnel.Bugs.SendEarlier("No such name", made, "Snow"));

		var bug = cairnel.Bugs.SendEarlier("0.0.9", made, "Snow");
		await Waiting.Until(() => bug.State == BugState.Sent);

		using var reader = running.Caller("read");
		var there = (await reader.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("bug");
		(there.GetProperty("version").GetString(), there.GetProperty("made").GetDateTimeOffset(), there.TryGetProperty("session", out _)).ShouldBe(("0.0.9", made, false));
	}

	[Test]
	public async Task A_bug_report_that_the_server_will_not_have_stays_here_and_holds_up_nothing_else()
	{
		await using var running = await Running.Start();
		await using var cairnel = running.Play();

		var tooMany = cairnel.Bugs.Send("Nine pictures", files: [.. Enumerable.Range(0, 9).Select(static i => new BugFile($"{i}.png", Some.Png))]);
		await Waiting.Until(() => tooMany.State == BugState.Refused);
		var long_ = cairnel.Bugs.Send(new string('a', 50_000));
		await Waiting.Until(() => long_.State == BugState.Sent);

		running.Left().ShouldBe([$"{tooMany.Id}.bug"]);
	}

	[Test]
	public async Task Two_copies_of_a_game_can_be_open_and_neither_takes_from_the_other()
	{
		await using var running = await Running.Start();
		await using var other = running.Play();
		string session;
		await using (var cairnel = running.Play())
		{
			session = Begin(cairnel);
			for (var i = 0; i < 20; i++)
			{
				cairnel.Session.Add(new GameEvent($"step-{i}", i));
				await Task.Delay(20);
			}
		}
		await Waiting.Until(() => running.Left().Length == 0);
		(await running.Lines(session)).Skip(1).Select(NameIn).ShouldBe(Enumerable.Range(0, 20).Select(static i => $"step-{i}"));
	}

	[Test]
	public async Task A_number_that_is_none_does_not_stop_the_game()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		await using (var cairnel = running.Play())
		{
			Begin(cairnel);
			cairnel.Session.Add(GameEvent.At(1, new Place("pond", double.NaN, 2))).ShouldBeTrue();
			cairnel.Session.Add(new GameEvent("fight", 2) { ["seconds"] = double.PositiveInfinity }).ShouldBeTrue();
			cairnel.Session.Add(new GameEvent("fight", 3) { ["foe"] = new string('a', 20_000) }).ShouldBeFalse();
			cairnel.Session.Add(GameEvent.At(4, new Place("pond"))).ShouldBeTrue();
		}
		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside")).GetProperty("aside").EnumerateArray().Select(static aside => aside.GetProperty("line").GetInt32()).ShouldBe([2, 3]);
	}

	[Test]
	public void A_key_goes_nowhere_that_anybody_could_read_it()
	{
		Should.Throw<ArgumentException>(static () => new GameServer(new Uri("http://cairnel.example.com"), "snail", "a key"));
		new GameServer(new Uri("https://example.com/cairnel/"), "snail", "a key").Address.ShouldBe(new Uri("https://example.com/cairnel/games/snail/"));
		Should.Throw<ArgumentException>(static () => new CairnelClient(new GameServer(new Uri("http://localhost:1"), "snail", "a key"), new MemoryStorage(), "Version 1"));
	}

	[Test]
	[Arguments(true)]
	[Arguments(false)]
	public void A_storage_keeps_what_it_is_given(bool isFolder)
	{
		var folder = Directory.CreateTempSubdirectory("cairnel-");
		try
		{
			IStorage storage = isFolder ? new FolderStorage(Path.Combine(folder.FullName, "not", "there")) : new MemoryStorage();
			storage.All().ShouldBeEmpty();
			storage.Read("one").ShouldBeEmpty();
			storage.Delete("one").ShouldBeTrue();
			storage.Write("one", "first"u8);
			storage.Write("one", "second"u8);
			Encoding.UTF8.GetString(storage.Read("one", 1, 3)).ShouldBe("eco");
			storage.Read("one", 100).ShouldBeEmpty();
			using (var growing = storage.Begin("two"))
			{
				growing.Add("a"u8);
				growing.Add("b"u8);
				Encoding.UTF8.GetString(storage.Read("two")).ShouldBe("ab");
				storage.Delete("two").ShouldBeFalse();
			}
			storage.All().ShouldBe(["one", "two"], ignoreOrder: true);
			storage.Delete("two").ShouldBeTrue();
			storage.All().ShouldBe(["one"]);
		}
		finally
		{
			folder.Delete(recursive: true);
		}
	}

	private static string Begin(CairnelClient cairnel)
	{
		if (cairnel.Consent.IsGiven is not true)
			cairnel.Consent.Answer(true);
		cairnel.Session.Begin().ShouldBeTrue();
		return cairnel.Session.Session.ShouldNotBeNull();
	}

	private static string? NameIn(string line) => JsonElement.Parse(line).GetProperty("event").GetString();

	private static IEnumerable<string?> NamesOnDisk(Running running) =>
		Encoding.UTF8.GetString(new FolderStorage(running.Unsent).Read(running.Left().ShouldHaveSingleItem())).Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(NameIn);

	/// <summary>Something that isn't the server.</summary>
	private static async Task<WebApplication> Answering(RequestDelegate answer)
	{
		var site = WebApplication.CreateSlimBuilder().Build();
		site.Urls.Add("http://127.0.0.1:0");
		site.Run(answer);
		await site.StartAsync();
		return site;
	}
}
