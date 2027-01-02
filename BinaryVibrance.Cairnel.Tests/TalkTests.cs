using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What is suggested about a bug report and what is said about it, by programs and by those who decide.</summary>
public sealed class TalkTests
{
	[Test]
	public async Task A_suggestion_waits_until_somebody_who_runs_the_game_says_yes_and_a_program_never_can()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		using var dora = await running.SignedIn("dora");

		(await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there, next to the heron", others = (string[])["Take the chair away"], @as = "Triage" })).StatusCode.ShouldBe(HttpStatusCode.Created);
		Waiting(await Bug(work)).ShouldBe([1]);

		(await Say(work, "", Some.Id, new { answers = Yes(1) })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await Say(dora, Games, Some.Id, new { answers = Yes(1) })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		Waiting(await Bug(work)).ShouldBe([1]);

		(await Say(emil, Games, Some.Id, new { text = "She looks tired", answers = Yes(1) })).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();

		var bug = await Bug(work);
		Waiting(bug).ShouldBeEmpty();
		var said = bug.GetProperty("thread").EnumerateArray().ShouldHaveSingleItem();
		(said.GetProperty("who").GetString(), said.GetProperty("text").GetString()).ShouldBe(("emil", "She looks tired"));
		var answer = said.GetProperty("answers")[0];
		(answer.GetProperty("says").GetString(), answer.GetProperty("asked").GetString()).ShouldBe(("yes", "Let her sit there, next to the heron"));
	}

	[Test]
	public async Task Nobody_says_yes_to_something_that_they_have_not_seen()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there" });

		(await work.PutAsJsonAsync("bugs/1001/suggestions/1", new { text = "Take the chair away", version = 1 })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await work.PutAsJsonAsync("bugs/1001/suggestions/1", new { text = "Paint the chair", version = 1 })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		(await Say(emil, Games, Some.Id, new { answers = Yes(1) })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		Waiting(await Bug(work)).ShouldBe([1]);
		(await Say(emil, Games, Some.Id, new { answers = Yes(1, version: 2) })).StatusCode.ShouldBe(HttpStatusCode.OK);

		// What was said to one doesn't count for the next
		(await work.PutAsJsonAsync("bugs/1001/suggestions/1", new { text = "Paint the chair", version = 2 })).StatusCode.ShouldBe(HttpStatusCode.OK);
		Waiting(await Bug(work)).ShouldBe([1]);
	}

	[Test]
	public async Task What_is_talked_over_waits_for_the_program_and_is_to_be_decided_again_once_it_has_answered()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there" });
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Have the heron look up" });

		await Say(emil, Games, Some.Id, new { text = "Why there?", answers = (object[])[new { suggestion = 1, version = 1, says = "talk" }], comments = (object[])[new { quote = "the chair", text = "Which one?" }] });
		Waiting(await Bug(work)).ShouldBe([2]);
		// Somebody else who only looks on says something
		using var dora = await running.SignedIn("dora");
		await Say(dora, Games, Some.Id, new { text = "I like it" });
		Waiting(await Bug(work)).ShouldBe([2]);

		await Say(work, "", Some.Id, new { text = "It is the only one", @as = "Triage" });
		Waiting(await Bug(work)).ShouldBe([1, 2]);

		(await work.DeleteAsync("bugs/1001/suggestions/2")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await work.DeleteAsync("bugs/1001/suggestions/2")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		Waiting(await Bug(work)).ShouldBe([1]);
		// Its number isn't for another
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Have the heron look down" });
		Waiting(await Bug(work)).ShouldBe([1, 3]);
	}

	[Test]
	public async Task Yes_confirms_what_a_player_reported_and_no_closes_it_and_both_can_be_taken_back()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "send", 2);
		using var emil = await running.SignedIn("emil");
		foreach (var number in (int[])[1001, 1002])
			await work.PostAsJsonAsync($"bugs/{number}/suggestions", new { text = "Let her sit there" });
		var (yes, no) = (Some.Id, Some.Id);

		await Say(emil, Games, yes, new { answers = Yes(1) });
		await Say(emil, Games, no, new { text = "She stands", answers = (object[])[new { suggestion = 1, version = 1, says = "no" }] }, 1002);

		(await Bug(work)).GetProperty("isVouchedFor").GetBoolean().ShouldBeTrue();
		var turnedDown = await Bug(work, 1002);
		turnedDown.GetProperty("isVouchedFor").GetBoolean().ShouldBeFalse();
		(turnedDown.GetProperty("closed").GetProperty("by").GetString(), turnedDown.GetProperty("closed").GetProperty("why").GetString()).ShouldBe(("emil", "She stands"));
		(await Say(emil, Games, Some.Id, new { answers = Yes(1) }, 1002)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		(await work.DeleteAsync($"bugs/1001/thread/{yes}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await emil.DeleteAsync($"{Games}bugs/1001/thread/{yes}")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await emil.DeleteAsync($"{Games}bugs/1002/thread/{no}")).StatusCode.ShouldBe(HttpStatusCode.OK);
		foreach (var number in (int[])[1001, 1002])
		{
			var bug = await Bug(work, number);
			bug.GetProperty("isVouchedFor").GetBoolean().ShouldBeFalse();
			bug.TryGetProperty("closed", out _).ShouldBeFalse();
			Waiting(bug).ShouldBe([1]);
		}
	}

	[Test]
	public async Task A_word_that_is_sent_twice_is_said_once_and_cannot_be_taken_back_once_somebody_has_answered()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		var id = Some.Id;

		(await Say(emil, Games, id, new { text = "Why there?" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Say(emil, Games, id, new { text = "Why there?" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Bug(work)).GetProperty("thread").GetArrayLength().ShouldBe(1);

		await Say(work, "", Some.Id, new { text = "It is the only one" });
		(await emil.DeleteAsync($"{Games}bugs/1001/thread/{id}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Bug(work)).GetProperty("thread").GetArrayLength().ShouldBe(2);
	}

	[Test]
	[Arguments("sorted")]
	[Arguments("tried")]
	[Arguments("suggested")]
	public async Task What_somebody_says_waits_until_a_program_has_done_something_about_it_and_can_be_taken_back_until_then(string done)
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		using var dora = await running.SignedIn("dora");
		await work.PatchAsJsonAsync("bugs/1001/sorting", new { note = "There is no other chair" });
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there" });
		(await IsHeard(work)).ShouldBeTrue();
		var id = Some.Id;
		await Say(emil, Games, id, new { answers = Yes(1) });
		(await IsHeard(work)).ShouldBeFalse();

		// Somebody who tidies the tags up is no program that has heard, and hasn't written the note either
		await dora.PatchAsJsonAsync($"{Games}bugs/1001/sorting", new { tags = (string[])["heron"] });
		(await IsHeard(work)).ShouldBeFalse();
		(await Bug(work)).GetProperty("sorting").TryGetProperty("by", out _).ShouldBeFalse();

		(done switch
		{
			"sorted" => await work.PatchAsJsonAsync("bugs/1001/sorting", new { isToDiscuss = false }),
			"tried" => await work.PostAsync("bugs/1001/evidence", new MultipartFormDataContent { { Example.Json("""{ "outcome": "seen", "text": "She stands" }"""), "finding" } }),
			_ => await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Have the heron look up" }),
		}).EnsureSuccessStatusCode();
		(await IsHeard(work)).ShouldBeTrue();
		(await emil.DeleteAsync($"{Games}bugs/1001/thread/{id}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task A_program_that_shows_a_suggestion_answers_it_with_the_key_that_speaks_for_whoever_makes_the_game()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var tool = running.Caller("trusted");
		var contents = new { format = 7, lines = (string[])["I *know* that pond."] };
		var made = await work.PostAsJsonAsync("bugs/1001/suggestions", new { kind = "line", title = "What the toad says", text = "> Is that a pond?", contents });
		made.StatusCode.ShouldBe(HttpStatusCode.Created);
		(await made.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("number").GetInt32().ShouldBe(1);

		// A list says how it stands, and what is sealed in it is only there for whoever asks for that one
		var listed = (await Bug(work)).GetProperty("suggestions")[0];
		(listed.GetProperty("kind").GetString(), listed.GetProperty("title").GetString(), listed.GetProperty("isOpen").GetBoolean()).ShouldBe(("line", "What the toad says", true));
		listed.TryGetProperty("contents", out _).ShouldBeFalse();
		(await Suggestion(work)).GetProperty("contents").GetRawText().ShouldBe("""{"format":7,"lines":["I *know* that pond."]}""");
		(await tool.GetAsync("bugs/1001/suggestions/1")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

		(await Answer(work, new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await Answer(tool, new { version = 1, says = "talk", text = "Would the heron know?" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		Waiting(await Bug(work)).ShouldBeEmpty();
		// What is said of another one is no answer to that
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Have the heron look up" });
		await Say(work, "", $"{Guid.NewGuid()}", new { text = "It may be shy", suggestion = 2, version = 1 });
		Waiting(await Bug(work)).ShouldBe([2]);
		await Say(work, "", $"{Guid.NewGuid()}", new { text = "It would", suggestion = 1, version = 1 });
		Waiting(await Bug(work)).ShouldBe([1, 2]);
		(await Say(tool, "", $"{Guid.NewGuid()}", new { text = "Then it has to say so", suggestion = 1, version = 1 })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		Waiting(await Bug(work)).ShouldBe([2]);

		(await work.PutAsJsonAsync("bugs/1001/suggestions/1", new { title = "What the toad says", text = "> A pond!", version = 1 })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Suggestion(work)).TryGetProperty("contents", out _).ShouldBeFalse();
		var late = await Answer(tool, new { version = 1, says = "yes" });
		late.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await late.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetInt32().ShouldBe(2);

		// It is sent again if nobody heard that it came through
		var theirs = new { version = 2, says = "words", text = "Better like this", contents = new { lines = (string[])["A POND!"] } };
		(await Answer(tool, theirs)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Answer(tool, theirs)).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();
		var bug = await Bug(work);
		Waiting(bug).ShouldBe([2]);
		bug.GetProperty("thread").EnumerateArray().Select(static one => (one.GetProperty("isOwners").GetBoolean(), one.GetProperty("text").GetString())).ShouldBe([(true, "Would the heron know?"), (false, "It may be shy"), (false, "It would"), (true, "Then it has to say so"), (true, "Better like this")]);
		var answer = (await Suggestion(work)).GetProperty("answer");
		(answer.GetProperty("says").GetString(), answer.GetProperty("text").GetString(), answer.GetProperty("contents").GetProperty("lines")[0].GetString()).ShouldBe(("words", "Better like this", "A POND!"));
	}

	[Test]
	public async Task A_program_cannot_answer_for_what_a_player_reported_or_once_it_is_closed()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "send");
		using var emil = await running.SignedIn("emil");
		using var tool = running.Caller("trusted");
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there" });

		(await Why(await Answer(tool, new { version = 1, says = "yes" }))).GetProperty("needsConfirming").GetBoolean().ShouldBeTrue();
		(await emil.PutAsync($"{Games}bugs/1001/confirmed", null)).EnsureSuccessStatusCode();
		(await Answer(tool, new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await work.PutAsJsonAsync("bugs/1001/closed", new { text = "She sits there now" })).EnsureSuccessStatusCode();
		(await Why(await Answer(tool, new { version = 1, says = "no" }))).GetProperty("isOpen").GetBoolean().ShouldBeFalse();
		(await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Take the chair away" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Bug(work)).GetProperty("suggestions")[0].GetProperty("isOpen").GetBoolean().ShouldBeFalse();

		static async Task<JsonElement> Why(HttpResponseMessage answer)
		{
			answer.StatusCode.ShouldBe(HttpStatusCode.Conflict);
			return await answer.Content.ReadFromJsonAsync<JsonElement>();
		}
	}

	[Test]
	[Arguments("""{}""")]
	[Arguments("""{ "text": " " }""")]
	[Arguments("""{ "answers": [{ "suggestion": 1, "version": 1, "says": "words" }] }""")]
	[Arguments("""{ "answers": [{ "suggestion": 1, "version": 1, "says": "yes" }, { "suggestion": 1, "version": 1, "says": "no" }] }""")]
	[Arguments("""{ "comments": [{ "quote": "", "text": "Which one?" }] }""")]
	[Arguments("""{ "text": "Why there?", "as": " " }""")]
	public async Task Something_has_to_be_said(string what)
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "Let her sit there" });

		(await emil.PutAsync($"{Games}bugs/1001/thread/{Some.Id}", Example.Json(what))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task How_far_somebody_has_read_is_the_same_on_all_their_computers_and_is_nobody_elses()
	{
		await using var running = await Running.WithGitHub();
		using var work = await Reported(running, "trusted");
		using var emil = await running.SignedIn("emil");
		using var cleo = await running.SignedIn("cleo");
		using var another = await running.SignedIn("emil");

		(await emil.PutAsJsonAsync($"{Games}bugs/1001/read", new { until = "2027-01-02T03:04:05.1234567Z" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		// An older look that gets there later changes nothing
		(await another.PutAsJsonAsync($"{Games}bugs/1001/read", new { until = "2027-01-01T03:04:05Z" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		await running.Close();
		await running.Open();

		(await another.GetStringAsync($"{Games}bugs/read")).ShouldBe("""{"1001":"2027-01-02T03:04:05.1234567Z"}""");
		(await cleo.GetStringAsync($"{Games}bugs/read")).ShouldBe("{}");
		(await work.GetStringAsync("bugs/read")).ShouldBe("{}");
		(await work.PutAsJsonAsync("bugs/1001/read", new { until = "2027-01-02T03:04:05Z" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	private const string Games = "games/snail/";

	// With somebody who looks, somebody who sorts and somebody who runs it
	private static async Task<HttpClient> Reported(Running running, string key, int many = 1)
	{
		foreach (var (role, name) in ((string, string)[])[("look", "cleo"), ("sort", "dora"), ("run", "emil")])
			await running.Join("snail", name, role);
		using var player = running.Caller(key);
		for (var i = 0; i < many; i++)
			(await player.PostAsync("bugs", Some.Bug(text: "How do you sit on the chair?"))).EnsureSuccessStatusCode();
		return running.Caller("work");
	}

	private static object[] Yes(int suggestion, int version = 1) => [new { suggestion, version, says = "yes" }];

	private static Task<HttpResponseMessage> Say(HttpClient who, string below, string id, object what, int number = 1001) => who.PutAsJsonAsync($"{below}bugs/{number}/thread/{id}", what);

	private static Task<HttpResponseMessage> Answer(HttpClient who, object what) => who.PutAsJsonAsync("bugs/1001/suggestions/1/answer", what);

	private static Task<JsonElement> Suggestion(HttpClient work) => work.GetFromJsonAsync<JsonElement>("bugs/1001/suggestions/1");

	private static Task<JsonElement> Bug(HttpClient work, int number = 1001) => work.GetFromJsonAsync<JsonElement>($"bugs/{number}");

	private static List<int> Waiting(JsonElement bug) => [.. bug.GetProperty("suggestions").EnumerateArray().Where(static one => one.GetProperty("isWaiting").GetBoolean()).Select(static one => one.GetProperty("number").GetInt32())];

	private static async Task<bool> IsHeard(HttpClient work) => (await Bug(work)).GetProperty("isHeard").GetBoolean();
}
