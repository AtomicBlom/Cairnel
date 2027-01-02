using System.Net;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Keys with just the scopes that they need, and what programs report with them.</summary>
public sealed class ScopeTests
{
	[Test]
	[Arguments("""{"scopes":[]}""")]
	[Arguments("""{"scopes":["everything"]}""")]
	[Arguments("""{"scopes":["send","read"]}""")]
	[Arguments("""{"scopes":["send","trusted"]}""")]
	[Arguments("""{"scopes":["trusted","suggest"]}""")]
	[Arguments("""{"scopes":["trusted","report"]}""")]
	[Arguments("""{"scopes":["trusted","sort"]}""")]
	[Arguments("""{"scopes":["trusted","group"]}""")]
	[Arguments("""{"scopes":["trusted","delete"]}""")]
	[Arguments("""{"kind":"work","scopes":["read"]}""")]
	[Arguments("""{"note":"for nothing"}""")]
	public async Task No_key_has_scopes_that_must_not_go_together(string wish)
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PostAsync("games/snail/keys", Example.Json(wish))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task A_key_keeps_its_scopes_and_one_from_before_there_were_any_does_what_it_did()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var program = running.WithKey(await running.KeyWith("suggest", "read", "read"));
		var kept = await File.ReadAllTextAsync(running.InGame("keys.json"));
		// Those that were made by their kind are written as they always were
		kept.ShouldContain("\"kind\":\"work\"", customMessage: kept);
		await running.Close();
		await running.Open();

		(await program.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
		using var work = running.Caller("work");
		(await work.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		var keys = (await owner.GetFromJsonAsync<JsonElement[]>("games/snail/keys"))!;
		keys.Select(static key => string.Join(' ', key.GetProperty("scopes").EnumerateArray())).ShouldBe(["send", "trusted", "version", "read", "read sort suggest group delete", "read suggest"]);
	}

	[Test]
	public async Task Whoever_has_a_key_of_the_game_hears_what_it_lacks_and_nobody_else_does()
	{
		await using var running = await Running.Start();
		using var reader = running.Caller("read");
		using var stranger = running.WithKey("cairnel_read_guess");

		using var refused = await reader.PostAsync("bugs", Some.Bug());
		refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		(await refused.Content.ReadAsStringAsync()).ShouldContain("send or trusted or report");
		using var unknown = await stranger.PostAsync("bugs", Some.Bug());
		(await unknown.Content.ReadAsStringAsync()).ShouldBeEmpty();
	}

	[Test]
	public async Task What_a_program_found_waits_for_whoever_runs_the_game()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var program = running.WithKey(await running.KeyWith("read", "report", "sort", "suggest", "group"));

		// It needs no picture
		using var sent = await program.PostAsync("bugs", Found("Two snails in the square", "Triage"));
		(sent.StatusCode, await sent.Content.ReadAsStringAsync()).ShouldBe((HttpStatusCode.Created, "1001"));
		var bug = await program.GetFromJsonAsync<JsonElement>("bugs/1001");
		var sender = bug.GetProperty("sender");
		(sender.GetProperty("isProgram").GetBoolean(), sender.GetProperty("isTrusted").GetBoolean(), bug.GetProperty("isVouchedFor").GetBoolean(), bug.GetProperty("bug").GetProperty("as").GetString()).ShouldBe((true, false, false, "Triage"));
		(await program.PutAsync("bugs/1001/confirmed", null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

		await program.PostAsJsonAsync("bugs/1001/suggestions", new { text = "The second one waits at the gate" });
		(await program.PutAsJsonAsync("bugs/1001/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		using var emil = await running.SignedIn("emil");
		(await emil.PutAsJsonAsync("games/snail/bugs/1001/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await program.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("isVouchedFor").GetBoolean().ShouldBeTrue();
	}

	[Test]
	[Arguments("fault")]
	[Arguments("request")]
	[Arguments("recommendation")]
	public async Task A_program_says_what_it_reports_and_is_taken_at_its_word_for_none_of_it(string kind)
	{
		await using var running = await Running.Start();
		using var program = running.WithKey(await running.KeyWith("read", "report"));
		(await program.PostAsync("bugs", Found("The gate is green", "Triage", kind))).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await program.PostAsync("bugs", Found("The gate is green", "Triage", "order"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		await running.Close();
		await running.Open();

		var bug = await program.GetFromJsonAsync<JsonElement>("bugs/1001");
		(bug.GetProperty("bug").GetProperty("kind").GetString(), bug.GetProperty("isVouchedFor").GetBoolean()).ShouldBe((kind, false));
	}

	[Test]
	public async Task A_program_can_close_what_a_program_found_and_never_what_a_player_sent()
	{
		await using var running = await Running.Start();
		using var program = running.WithKey(await running.KeyWith("read", "report", "sort", "delete"));
		using var stranger = running.Caller("send");
		await program.PostAsync("bugs", Found("It isn't so after all", "Fixer"));
		await stranger.PostAsync("bugs", Some.Bug());

		(await program.DeleteAsync("bugs/1001")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await program.PutAsJsonAsync("bugs/1001/closed", new { text = "I was wrong" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await program.PutAsJsonAsync("bugs/1002/closed", new { text = "Never mind" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task A_program_cannot_close_what_a_player_sent_by_way_of_what_it_found()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var program = running.WithKey(await running.KeyWith("read", "report", "sort"));
		using var stranger = running.Caller("send");
		using var emil = await running.SignedIn("emil");
		await stranger.PostAsync("bugs", Some.Bug());
		await program.PostAsync("bugs", Found("The same again", "Triage"));
		await program.PostAsync("bugs", Found("And again", "Triage"));

		(await program.PutAsync("bugs/1001/same-as/1002", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await program.PutAsync("bugs/1003/same-as/1001", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
		// Somebody else may say so, and that still doesn't let a program deal with it
		(await emil.PutAsync("games/snail/bugs/1001/same-as/1002", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await program.PutAsJsonAsync("bugs/1002/closed", new { text = "Never mind" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await program.PostAsync("bugs", Found("One more", "Triage"));
		(await program.PutAsync("bugs/1002/same-as/1004", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await emil.PutAsJsonAsync("games/snail/bugs/1002/closed", new { text = "It is meant to be so" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
	}

	[Test]
	public async Task Only_a_program_that_reports_says_what_it_is_called()
	{
		await using var running = await Running.Start();
		foreach (var kind in (string[])["send", "trusted"])
		{
			using var game = running.Caller(kind);
			(await game.PostAsync("bugs", Found("I am Triage", "Triage"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest, kind);
		}
		using var ours = running.Caller("trusted");
		(await ours.PostAsync("bugs", Found("I would have it blue", null, "recommendation"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		// Nor does it have a name that is read the other way round
		using var program = running.WithKey(await running.KeyWith("report"));
		(await program.PostAsync("bugs", Found("I am Triage", "\u202Eegairt"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task A_program_that_goes_astray_is_stopped_and_players_still_get_through()
	{
		await using var running = await Running.Start();
		using var program = running.WithKey(await running.KeyWith("report", "sort"));
		var first = Some.Id;
		await program.PostAsync("bugs", Some.Bug(first));
		for (var i = 1; i < BugStore.MostOfPrograms; i++)
			(await program.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await program.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		// It may not have heard that one came through
		(await program.PostAsync("bugs", Some.Bug(first))).StatusCode.ShouldBe(HttpStatusCode.OK);
		using var stranger = running.Caller("send");
		(await stranger.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);
		// One that is said to be the same as another still counts
		await program.PutAsync("bugs/1002/same-as/1001", null);
		(await program.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await program.PutAsJsonAsync("bugs/1003/closed", new { text = "Dealt with" });
		(await program.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task What_programs_found_fills_a_quarter_of_the_room_and_pushes_nothing_out()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var program = running.WithKey(await running.KeyWith("report"));
		using var ours = running.Caller("trusted");
		using var work = running.Caller("work");
		await owner.PutAsJsonAsync("games/snail", new { title = "snail", room = new { bugs = 1 } });
		await ours.PostAsync("bugs", Big());
		await work.PutAsJsonAsync("bugs/1001/closed", new { text = "Dealt with" });

		(await program.PostAsync("bugs", Big())).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await program.PostAsync("bugs", Big())).StatusCode.ShouldBe(HttpStatusCode.InsufficientStorage);

		(await work.GetAsync("bugs/1001")).StatusCode.ShouldBe(HttpStatusCode.OK);
		using var stranger = running.Caller("send");
		(await stranger.PostAsync("bugs", Big())).StatusCode.ShouldBe(HttpStatusCode.Created);

		static HttpContent Big() => Some.Bug(files: ("garden.html", new byte[200 << 10]));
	}

	[Test]
	public async Task What_programs_found_takes_no_place_from_players()
	{
		await using var running = await Running.Start();
		var folder = running.Inside("many");
		for (var number = 1001; number < 1001 + BugStore.MostOfStrangers; number++)
			await File.WriteAllTextAsync(Path.Combine(Directory.CreateDirectory(Path.Combine(folder, $"{number}")).FullName, "bug.json"),
				JsonSerializer.Serialize(new { number, came = "2027-01-01T12:00:00Z", bug = new { id = Some.Id, version = "0.2", made = "2027-01-01T12:00:00Z" }, files = Array.Empty<object>(), sender = new { key = 1, isTrusted = false, isProgram = true } }));
		var store = new BugStore(folder, static () => 1 << 30);

		using var one = store.Prepare(100, isFromStranger: true);
		one.ShouldNotBeNull();
	}

	[Test]
	public async Task What_a_player_sends_is_written_as_it_was_before_programs_reported_anything()
	{
		await using var running = await Running.Start();
		using var stranger = running.Caller("send");
		await stranger.PostAsync("bugs", Some.Bug());
		var kept = await File.ReadAllTextAsync(Directory.GetFiles(running.InGame("bugs"), "bug.json", SearchOption.AllDirectories).ShouldHaveSingleItem());
		// An older server refuses a whole game over a word that it doesn't know
		kept.ShouldNotContain("isProgram");
	}

	private static MultipartFormDataContent Found(string text, string? who, string? kind = null) => Some.Form(JsonSerializer.Serialize(new { id = Some.Id, version = "0.2", made = "2027-01-01T12:00:00Z", text, @as = who, kind }, Said));

	private static readonly JsonSerializerOptions Said = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
}
