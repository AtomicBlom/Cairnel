using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What there is to settle, what a yes makes of it, and what it overturns.</summary>
public sealed class QuestionTests
{
	private const string Games = "games/snail/";

	[Test]
	public async Task A_yes_changes_what_is_settled_and_says_why()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		(await work.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		var number = await Ask(work);
		await Suggest(work, number, "She sleeps in the pond", "It is where the heron can't see her", ("where-she-sleeps", "She sleeps in the pond.", 0, "Where she sleeps"));
		(await Pages(work)).ShouldBeEmpty();

		(await Say(emil, number, "Under the lily, then", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();

		var page = (await Pages(work)).ShouldHaveSingleItem();
		(Text(page, "name"), Text(page, "title"), Text(page, "text")).ShouldBe(("where-she-sleeps", "Where she sleeps", "She sleeps in the pond."));
		var decision = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.ShouldHaveSingleItem();
		(Text(decision, "title"), Text(decision, "why"), Text(decision, "said"), Text(decision, "by")).ShouldBe(("She sleeps in the pond", "It is where the heron can't see her", "Under the lily, then", "emil"));
		decision.GetProperty("question").GetInt32().ShouldBe(number);
		decision.TryGetProperty("overturns", out _).ShouldBeFalse();
		page.GetProperty("version").GetInt32().ShouldBe(Number(decision));
		var question = await Question(work, number);
		question.GetProperty("closed").GetProperty("by").GetString().ShouldBe("emil");
		question.GetProperty("decisions").EnumerateArray().Select(static one => one.GetInt32()).ShouldBe([Number(decision)]);
	}

	[Test]
	public async Task Questions_and_decisions_are_counted_along_with_the_reports()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		using var emil = await Emil(running);
		await ours.PostAsync("bugs", Some.Bug());
		var question = await Ask(work);
		await Suggest(work, question, "So", "Because", ("one", "So.", 0, "One"));
		await Say(emil, question, "", Yes(1));
		await ours.PostAsync("bugs", Some.Bug());

		question.ShouldBe(1002);
		Number((await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Single()).ShouldBe(1003);
		(await work.GetFromJsonAsync<JsonElement[]>("bugs"))!.Select(Number).ShouldBe([1001, 1004]);
	}

	[Test]
	public async Task A_program_never_settles_anything_and_neither_does_a_key_what_came_from_a_stranger()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		using var player = running.Caller("send");
		using var emil = await Emil(running);
		await running.Join("snail", "dora", "sort");
		using var dora = await running.SignedIn("dora");
		var number = await Ask(work);
		await Suggest(work, number, "So", "Because", ("one", "So.", 0, "One"));

		(await Say(work, number, "", Yes(1), below: "")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await work.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await Say(dora, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await Pages(work)).ShouldBeEmpty();
		(await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Pages(work)).ShouldHaveSingleItem();

		var strange = int.Parse(await (await player.PostAsync("bugs", Some.Bug())).Content.ReadAsStringAsync());
		var second = await Ask(work, new { title = "And then?", text = "A player asks", reports = (int[])[strange] });
		await Suggest(work, second, "Then", "Because", ("two", "Then.", 0, "Two"));
		(await ours.PutAsJsonAsync($"questions/{second}/suggestions/1/answer", new { version = 1, says = "yes" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Pages(work)).Count.ShouldBe(1);
		(await Say(emil, second, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Pages(work)).Count.ShouldBe(2);
	}

	[Test]
	public async Task Every_sentence_knows_who_put_it_there_and_what_it_took_the_place_of()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var first = await Settle(work, emil, "It falls into the pond", "It is weak", ("the-heron", "It flies off. It falls into the pond. Nobody sees it again.", 0, "The heron"));

		var second = await Settle(work, emil, "It never falls", "That was too sad", ("the-heron", "It flies off. It only dips. Nobody sees it again.", first, null));

		(await Decision(work, second)).GetProperty("overturns").EnumerateArray().Select(static one => one.GetInt32()).ShouldBe([first]);
		var page = (await Pages(work)).Single();
		page.GetProperty("parts").EnumerateArray().Select(static part => (Text(part, "text").Trim(), part.GetProperty("decision").GetInt32())).ShouldBe([("It flies off.", first), ("It only dips.", second), ("Nobody sees it again.", first)]);
		var gone = (await Decision(work, second)).GetProperty("pages")[0].GetProperty("parts").EnumerateArray().Single(static part => Text(part, "is") == "goes");
		(Text(gone, "text").Trim(), gone.GetProperty("decision").GetInt32()).ShouldBe(("It falls into the pond.", first));
	}

	[Test]
	public async Task Several_changes_to_one_page_go_together_if_they_are_about_different_words()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep. It is cold.\n\n- A lily\n- A frog", 0, "The pond"));
		var number = await Ask(work);
		await Suggest(work, number, "Warm", "She swims", ("pond", "It is deep. It is warm.\n\n- A lily\n- A frog", was, null));
		await Suggest(work, number, "A duck", "It is funny", ("pond", "It is deep. It is cold.\n\n- A lily\n- A frog\n- A duck", was, null));
		await Suggest(work, number, "A newt", "It is quiet", ("pond", "It is deep. It is cold.\n\n- A lily\n- A frog\n- A newt", was, null));
		await Suggest(work, number, "And old", "Somebody dug it", ("pond", "It is deep. It is cold. It is old.\n\n- A lily\n- A frog", was, null));

		(await Say(emil, number, "", Yes(1), Yes(2), Yes(3), Yes(4))).StatusCode.ShouldBe(HttpStatusCode.OK);

		Text((await Pages(work)).Single(), "text").ShouldBe("It is deep. It is warm. It is old.\n\n- A lily\n- A frog\n- A duck\n- A newt");
		(await Question(work, number)).GetProperty("decisions").GetArrayLength().ShouldBe(4);
	}

	[Test]
	public async Task Of_two_changes_to_the_same_words_the_second_has_to_be_suggested_again_and_nothing_is_half_done()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep. It is cold.", 0, "The pond"));
		var number = await Ask(work);
		await Suggest(work, number, "Warm", "She swims", ("pond", "It is deep. It is warm.", was, null));
		await Suggest(work, number, "Frozen", "She skates", ("pond", "It is deep. It is frozen.", was, null));

		var both = await Say(emil, number, "", Yes(1), Yes(2));
		(both.StatusCode, (await both.Content.ReadAsStringAsync()).Contains("The pond has been changed since")).ShouldBe((HttpStatusCode.Conflict, true));
		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Length.ShouldBe(1);
		Waiting(await Question(work, number)).ShouldBe([1, 2]);

		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Say(emil, number, "", Yes(2))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		Text((await Pages(work)).Single(), "text").ShouldBe("It is deep. It is warm.");
	}

	[Test]
	public async Task A_yes_that_is_taken_back_was_never_said_unless_something_has_come_of_it()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var first = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var number = await Ask(work);
		await Suggest(work, number, "Shallow", "She drowns", ("pond", "It is shallow.", first, null));
		var said = Some.Id;
		await Say(emil, number, "", said, Yes(1));
		Text((await Pages(work)).Single(), "text").ShouldBe("It is shallow.");

		(await emil.DeleteAsync($"{Games}questions/{number}/thread/{said}")).StatusCode.ShouldBe(HttpStatusCode.OK);

		Text((await Pages(work)).Single(), "text").ShouldBe("It is deep.");
		var question = await Question(work, number);
		(question.TryGetProperty("closed", out _), question.TryGetProperty("decisions", out _)).ShouldBe((false, false));
		Waiting(question).ShouldBe([1]);

		said = Some.Id;
		await Say(emil, number, "", said, Yes(1));
		var second = (await Question(work, number)).GetProperty("decisions")[0].GetInt32();
		(await work.PutAsJsonAsync($"decisions/{second}/built", new { text = "1a2b3c" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await emil.DeleteAsync($"{Games}questions/{number}/thread/{said}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync($"decisions/{second}/built")).StatusCode.ShouldBe(HttpStatusCode.OK);
		await Settle(work, emil, "Muddy", "She digs", ("pond", "It is shallow. It is muddy.", second, null));
		(await emil.DeleteAsync($"{Games}questions/{number}/thread/{said}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		Text((await Pages(work)).Single(), "text").ShouldBe("It is shallow. It is muddy.");
	}

	[Test]
	public async Task Another_way_that_says_what_it_changes_settles_it_and_any_other_words_go_back_to_the_program()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		(await work.PostAsJsonAsync($"questions/{number}/suggestions", new
		{
			title = "One chair",
			text = "She is by herself",
			others = (string[])["Two chairs", "Ask me again in the garden"],
			settles = Settles(null, ("chairs", "There is one chair.", 0, "The chairs")),
			otherSettles = new Dictionary<string, object> { ["Two chairs"] = Settles("The heron sits down as well", ("chairs", "There are two chairs.", 0, "The chairs")) },
		})).StatusCode.ShouldBe(HttpStatusCode.Created);

		await Say(emil, number, "", new { suggestion = 1, version = 1, says = "words", text = "Ask me again in the garden" });
		var question = await Question(work, number);
		(question.TryGetProperty("closed", out _), question.GetProperty("isHeard").GetBoolean()).ShouldBe((false, false));

		await Say(emil, number, "", new { suggestion = 1, version = 1, says = "words", text = "Two chairs" });
		Text((await Pages(work)).ShouldHaveSingleItem(), "text").ShouldBe("There are two chairs.");
		var decision = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Single();
		(Text(decision, "title"), Text(decision, "why"), decision.TryGetProperty("said", out _)).ShouldBe(("Two chairs", "The heron sits down as well", false));
		(await Question(work, number)).TryGetProperty("closed", out _).ShouldBeTrue();
	}

	[Test]
	public async Task What_is_turned_down_is_still_there_to_be_found()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		await Suggest(work, number, "A dragon", "It is big", ("dragon", "There is a dragon.", 0, "The dragon"));

		await Say(emil, number, "It is a game about a snail", new { suggestion = 1, version = 1, says = "no" });

		var question = await Question(work, number);
		question.GetProperty("closed").GetProperty("why").GetString().ShouldBe("It stays as it is.");
		Text(question.GetProperty("suggestions")[0].GetProperty("answer"), "text").ShouldBe("It is a game about a snail");
		(await Pages(work)).ShouldBeEmpty();
		// It can be asked again, and then wants something new to be suggested
		(await work.DeleteAsync($"questions/{number}/closed")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Question(work, number)).TryGetProperty("closed", out _).ShouldBeFalse();
	}

	[Test]
	public async Task Nothing_is_suggested_that_a_yes_could_not_settle()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		using var emil = await Emil(running);
		await ours.PostAsync("bugs", Some.Bug());
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var number = await Ask(work);

		await Refused(HttpStatusCode.Conflict, null, "what would be settled");
		await Refused(HttpStatusCode.Conflict, Settles(null, ("pond", "It is shallow.", 0, null)), $"{was} changed it last");
		await Refused(HttpStatusCode.Conflict, Settles(null, ("pond", "It is deep.\n", was, "The pond")), "says that already");
		await Refused(HttpStatusCode.Conflict, Settles(null, ("moat", "It is deep.", 0, null)), "has to have a title");
		await Refused(HttpStatusCode.BadRequest, Settles(null, ("The moat", "It is deep.", 0, "The moat")), null);
		await Refused(HttpStatusCode.BadRequest, Settles(null, ("moat", "It is deep.", 0, "The moat"), ("moat", "It is wide.", 0, "The moat")), null);
		foreach (var name in (string[])["readme", "con", "com1"])
			await Refused(HttpStatusCode.BadRequest, Settles(null, (name, "It is deep.", 0, "The moat")), null);
		(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { text = "x", others = (string[])["y", "y "], settles = Settles(null, ("moat", "One.", 0, "The moat")) })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		await Refused(HttpStatusCode.BadRequest, new { pages = Array.Empty<object>() }, null);
		await Refused(HttpStatusCode.BadRequest, new { pages = (object[])[new { name = "moat", title = "The moat", text = "It is deep.", goesBy = (string?[])[null] }] }, null);
		(await work.PostAsJsonAsync("questions", new { title = "How deep is the moat?", pages = (string?[])[null] })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		await Refused(HttpStatusCode.Conflict, new { pages = (object[])[new { name = "moat", title = "The moat", text = "It is deep.", goesBy = (string[])["wall"] }] }, "no page called wall");
		// Another way says by itself why it would be that
		(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { text = "x", others = (string[])["y"], settles = Settles(null, ("moat", "One.", 0, "The moat")), otherSettles = new { y = Settles(null, ("moat", "Two.", 0, "The moat")) } })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		// A report is only put right
		(await work.PostAsJsonAsync("bugs/1001/suggestions", new { text = "x", settles = Settles(null, ("moat", "One.", 0, "The moat")) })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Question(work, number)).TryGetProperty("suggestions", out _).ShouldBeFalse();

		async Task Refused(HttpStatusCode status, object? settles, string? why)
		{
			using var answer = await work.PostAsJsonAsync($"questions/{number}/suggestions", settles is null ? new { text = "x" } : (object)new { text = "x", settles });
			var said = await answer.Content.ReadAsStringAsync();
			answer.StatusCode.ShouldBe(status, said);
			if (why is not null)
				said.ShouldContain(why);
		}
	}

	[Test]
	public async Task What_rests_on_a_page_is_to_be_looked_at_again_once_that_changes()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var pond = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var number = await Ask(work);
		await work.PostAsJsonAsync($"questions/{number}/suggestions", new { text = "She can't swim", settles = new { pages = (object[])[new { name = "the-lily", title = "The lily", text = "She sits on it.", goesBy = (string[])["pond"] }] } });
		await Say(emil, number, "", Yes(1));
		(await ToCheck()).ShouldBeNull();

		var shallow = await Settle(work, emil, "Shallow", "She drowns", ("pond", "It is shallow.", pond, null));
		(await ToCheck()).ShouldBe([shallow]);

		(await work.PutAsJsonAsync("settled/the-lily/checked", new { until = shallow })).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();
		(await ToCheck()).ShouldBeNull();

		var dry = await Settle(work, emil, "Dry", "It is summer", ("pond", "It is dry.", shallow, null));
		(await ToCheck()).ShouldBe([dry]);

		async Task<int[]?> ToCheck() => (await work.GetFromJsonAsync<JsonElement>("settled/the-lily")).TryGetProperty("toCheck", out var all) ? [.. all.EnumerateArray().Select(static one => one.GetInt32())] : null;
	}

	[Test]
	public async Task A_slip_of_the_pen_is_put_right_without_anything_being_overturned()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is depe. It is cold.", 0, "The pond"));
		var number = await Ask(work);
		await work.PostAsJsonAsync($"questions/{number}/suggestions", new { text = "A slip", settles = new { isSlip = true, pages = (object[])[new { name = "pond", text = "It is deep. It is cold.", was }] } });

		await Say(emil, number, "", Yes(1));

		var page = (await Pages(work)).Single();
		Text(page, "text").ShouldBe("It is deep. It is cold.");
		page.GetProperty("parts").EnumerateArray().Select(static part => part.GetProperty("decision").GetInt32()).ShouldBe([was, was]);
		(await Decision(work, page.GetProperty("version").GetInt32())).TryGetProperty("overturns", out _).ShouldBeFalse();
	}

	[Test]
	public async Task A_question_waits_for_others_but_never_for_one_that_waits_for_it()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		var first = await Ask(work);
		var second = await Ask(work, new { title = "Second", text = "x", after = (int[])[first] });
		var third = await Ask(work, new { title = "Third", text = "x", after = (int[])[second] });

		(await Patch(first, new { after = (int[])[third] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Patch(first, new { after = (int[])[first] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Patch(first, new { after = (int[])[4000] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Patch(first, new { reports = (int[])[4000] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		// What isn't said stays as it is
		(await Patch(third, new { until = "2999-01-01" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		var question = await Question(work, third);
		(Text(question, "title"), Text(question, "until"), question.GetProperty("after")[0].GetInt32()).ShouldBe(("Third", "2999-01-01", second));
		(await Patch(third, new { until = "2001-01-01", after = Array.Empty<int>() })).StatusCode.ShouldBe(HttpStatusCode.OK);
		question = await Question(work, third);
		(question.TryGetProperty("until", out _), question.TryGetProperty("after", out _)).ShouldBe((false, false));

		Task<HttpResponseMessage> Patch(int number, object what) => work.PatchAsJsonAsync($"questions/{number}", what);
	}

	[Test]
	public async Task A_question_says_which_words_of_its_reports_it_came_from()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var player = running.Caller("trusted");
		(await player.PostAsync("bugs", Some.Bug(text: "Why is there a heron here?"))).EnsureSuccessStatusCode();
		(await player.PostAsync("bugs", Some.Bug(text: "The pond is empty"))).EnsureSuccessStatusCode();

		(await work.PostAsJsonAsync("questions", new { title = "Is it a stork?", text = "x", reports = (int[])[1001], quotes = new Dictionary<int, string> { [1001] = "a stork" } })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PostAsJsonAsync("questions", new { title = "Is it a stork?", text = "x", reports = (int[])[1001], quotes = new Dictionary<int, string> { [1002] = "The pond" } })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		var number = await Ask(work, new { title = "Is it a stork?", text = "x", reports = (int[])[1001, 1002], quotes = new Dictionary<int, string> { [1001] = "a heron", [1002] = "The pond" } });
		(await Question(work, number)).GetProperty("quotes").GetProperty("1001").GetString().ShouldBe("a heron");

		// What it isn't about any more isn't quoted either
		(await work.PatchAsJsonAsync($"questions/{number}", new { reports = (int[])[1001] })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Question(work, number)).GetProperty("quotes").EnumerateObject().ShouldHaveSingleItem().Name.ShouldBe("1001");
	}

	[Test]
	public async Task A_program_closes_no_question_while_somebody_waits_for_an_answer()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		await Say(emil, number, "What about the heron?");

		(await work.PutAsJsonAsync($"questions/{number}/closed", new { text = "Nothing to settle" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Say(work, number, "It is asleep", below: "");
		(await work.PutAsJsonAsync($"questions/{number}/closed", new { text = "Nothing to settle" })).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await Say(emil, number, "And the frog?")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task What_somebody_asks_waits_for_a_program_until_one_has_something_to_suggest()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		using var asked = await emil.PostAsJsonAsync($"{Games}questions", new { title = "Is the pond too deep?", text = "She drowned" });
		var number = Number(await asked.Content.ReadFromJsonAsync<JsonElement>());

		(await Question(work, number)).GetProperty("isHeard").GetBoolean().ShouldBeFalse();
		(await work.PutAsJsonAsync($"questions/{number}/closed", new { text = "No" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		await Suggest(work, number, "Shallower", "She drowned", ("pond", "It is shallow.", 0, "The pond"));
		(await Question(work, number)).GetProperty("isHeard").GetBoolean().ShouldBeTrue();
	}

	[Test]
	public async Task Among_all_of_them_a_decision_only_says_what_went_and_what_came()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep. It is cold. It is old. It is wet.", 0, "The pond"));
		var now = await Settle(work, emil, "Warm", "She swims", ("pond", "It is deep. It is cold. It is warm. It is wet.", was, null));

		var all = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!;
		all[^1].GetProperty("pages")[0].GetProperty("parts").EnumerateArray().Select(static part => (Text(part, "is"), Text(part, "text").Trim())).ShouldBe([("stays", ""), ("goes", "It is old."), ("comes", "It is warm."), ("stays", "")]);
		(await Decision(work, now)).GetProperty("pages")[0].GetProperty("parts").GetArrayLength().ShouldBe(5);
		(await work.GetFromJsonAsync<JsonElement[]>("questions"))![^1].GetProperty("suggestions")[0].GetProperty("settles").GetProperty("pages")[0].GetProperty("parts").GetArrayLength().ShouldBe(4);
	}

	[Test]
	public async Task A_question_that_something_was_decided_by_is_never_gone()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var (kept, other) = ((await work.GetFromJsonAsync<JsonElement[]>("questions"))!.Select(Number).Single(), await Ask(work));

		(await work.DeleteAsync($"questions/{kept}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync($"questions/{other}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		(await work.GetFromJsonAsync<JsonElement[]>("questions"))!.Select(Number).ShouldBe([kept]);
	}

	[Test]
	public async Task A_decision_that_was_cut_off_before_its_yes_was_written_is_none()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var file = Directory.GetFiles(running.InGame("settled"), "decision-*.json").Single();
		await running.Close();
		var cut = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsObject();
		(cut["number"], cut["message"]) = (1099, Some.Id);
		await File.WriteAllTextAsync(running.InGame("settled", "decision-1099.json"), cut.ToJsonString());
		await running.Open();

		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Length.ShouldBe(1);
		Text((await Pages(work)).Single(), "text").ShouldBe("It is deep.");
	}

	[Test]
	public async Task A_program_that_goes_astray_asks_only_so_much()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		for (var i = 0; i < Server.Questions.QuestionStore.MostOfPrograms; i++)
			await Ask(work);

		(await work.PostAsJsonAsync("questions", new { title = "One more", text = "x" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await emil.PostAsJsonAsync($"{Games}questions", new { title = "One more", text = "x" })).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task What_was_settled_is_settled_only_once_and_stays_as_it_was_asked()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "It is what there is", ("pond", "It is deep.", 0, "The pond"));
		var number = await Ask(work);
		await Suggest(work, number, "Cold", "She shivers", ("pond", "It is deep. It is cold.", was, null));
		await Suggest(work, number, "Old", "It has moss", ("pond", "It is deep. It is old.", was, null));
		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Say(ours, number, "", Yes(1), below: "")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Say(emil, number, "", new { suggestion = 1, version = 1, says = "no" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "no" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PutAsJsonAsync($"questions/{number}/suggestions/1", new { version = 1, text = "x", settles = Settles(null, ("moat", "One.", 0, "The moat")) })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync($"questions/{number}/suggestions/1")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PatchAsJsonAsync($"questions/{number}", new { title = "Something else?" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PatchAsJsonAsync($"questions/{number}", new { tags = (string[])["pond"] })).StatusCode.ShouldBe(HttpStatusCode.OK);
		Text((await Pages(work)).Single(), "text").ShouldBe("It is deep. It is cold.");
		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.Length.ShouldBe(2);

		// There is nothing left to answer then
		(await work.DeleteAsync($"questions/{number}/suggestions/2")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Question(work, number)).GetProperty("closed").GetProperty("by").GetString().ShouldBe("emil");
		(await work.PatchAsJsonAsync($"questions/{number}", new { tags = (string[])["moat"] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task What_begins_a_page_never_goes_along_with_what_has_begun_it_since()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		await Suggest(work, number, "One", "She is alone", ("chairs", "There is one chair.", 0, "The chair"));
		await Suggest(work, number, "Two", "The frog visits", ("chairs", "There are two chairs.", 0, "The chairs"));

		(await Say(emil, number, "", Yes(1), Yes(2))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Pages(work)).ShouldBeEmpty();
		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Say(emil, number, "", Yes(2))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		Text((await Pages(work)).Single(), "text").ShouldBe("There is one chair.");
	}

	[Test]
	public async Task What_is_added_to_a_page_that_is_gone_since_is_no_page()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var (first, said) = (await Ask(work), Some.Id);
		await Suggest(work, first, "Deep", "She dives", ("pond", "It is deep.", 0, "The pond"));
		(await Say(emil, first, "", said, Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		var was = (await Pages(work)).Single().GetProperty("version").GetInt32();
		var second = await Ask(work);
		await Suggest(work, second, "Cold", "She shivers", ("pond", "It is deep. It is cold.", was, null));
		(await emil.DeleteAsync($"{Games}questions/{first}/thread/{said}")).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await Say(emil, second, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Pages(work)).ShouldBeEmpty();
	}

	[Test]
	public async Task Two_changes_to_what_a_page_is_called_or_rests_on_never_both_go_through()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		foreach (var name in (string[])["sun", "rain"])
			await Settle(work, emil, name, "x", (name, "It is there.", 0, name));
		var was = await Settle(work, emil, "So far", "x", ("pond", "It is deep.", 0, "The pond"));
		var number = await Ask(work);
		foreach (var (title, rests) in ((string?, string[]?)[])[("The lake", null), ("The puddle", null), (null, ["sun"]), (null, ["rain"])])
			(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { text = "x", settles = new { pages = (object[])[new { name = "pond", text = "It is deep.", was, title, goesBy = rests }] } })).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await Say(emil, number, "", Yes(1), Yes(3))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Say(emil, number, "", Yes(2))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Say(emil, number, "", Yes(4))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		var page = await work.GetFromJsonAsync<JsonElement>("settled/pond");
		(Text(page, "title"), page.GetProperty("goesBy")[0].GetString()).ShouldBe(("The lake", "sun"));
		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.SelectMany(static one => one.GetProperty("pages").EnumerateArray()).Count(static edit => edit.TryGetProperty("titleWas", out var called) && called.GetString() == "The pond").ShouldBe(1);
	}

	[Test]
	public async Task A_program_that_says_what_another_way_is_called_chooses_that_way()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		var number = await Ask(work);
		(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { title = "One chair", text = "She is alone", others = (string[])["Two chairs"], settles = Settles(null, ("chairs", "There is one chair.", 0, "The chairs")), otherSettles = new Dictionary<string, object> { ["Two chairs"] = Settles("The frog visits", ("chairs", "There are two chairs.", 0, "The chairs")) } })).StatusCode.ShouldBe(HttpStatusCode.Created);

		// It may not have heard that it came through
		for (var i = 0; i < 2; i++)
			(await ours.PutAsJsonAsync($"questions/{number}/suggestions/1/answer", new { version = 1, says = "words", text = "Two chairs" })).StatusCode.ShouldBe(HttpStatusCode.OK);

		Text((await Pages(work)).Single(), "text").ShouldBe("There are two chairs.");
		var decision = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.ShouldHaveSingleItem();
		(Text(decision, "title"), decision.TryGetProperty("said", out _)).ShouldBe(("Two chairs", false));
		(await Question(work, number)).TryGetProperty("closed", out _).ShouldBeTrue();
	}

	[Test]
	public async Task A_yes_that_could_not_be_written_down_settles_nothing()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		await Suggest(work, number, "So", "Because", ("one", "So.", 0, "One"));
		var inTheWay = Directory.CreateDirectory(running.InGame("questions", $"{number}", "question.json.new"));

		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
		(await Pages(work)).ShouldBeEmpty();
		(await work.GetFromJsonAsync<JsonElement[]>("decisions"))!.ShouldBeEmpty();

		inTheWay.Delete();
		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Pages(work)).ShouldHaveSingleItem();
	}

	[Test]
	public async Task However_much_programs_write_whoever_runs_the_game_can_still_ask_and_answer()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var number = await Ask(work);
		await Suggest(work, number, "So", "Because", ("one", "So.", 0, "One"));
		var (status, much) = (HttpStatusCode.Created, new { title = "Much", text = new string('ж', 40_000) });
		for (var i = 0; i < Server.Questions.QuestionStore.MostOfPrograms && status == HttpStatusCode.Created; i++)
		{
			using var answer = await work.PostAsJsonAsync("questions", much);
			status = answer.StatusCode;
		}

		status.ShouldBe(HttpStatusCode.InsufficientStorage);
		(await emil.PostAsJsonAsync($"{Games}questions", much)).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await Say(emil, number, "With words of my own", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	public async Task No_key_says_that_a_question_is_not_about_what_a_stranger_sent()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		using var player = running.Caller("send");
		using var emil = await Emil(running);
		var strange = int.Parse(await (await player.PostAsync("bugs", Some.Bug())).Content.ReadAsStringAsync());
		var number = await Ask(work, new { title = "And then?", text = "A player asks", reports = (int[])[strange] });
		var none = new { reports = Array.Empty<int>() };

		(await work.PatchAsJsonAsync($"questions/{number}", none)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await ours.PatchAsJsonAsync($"questions/{number}", none)).StatusCode.ShouldNotBe(HttpStatusCode.OK);
		(await emil.PatchAsJsonAsync($"{Games}questions/{number}", none)).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	public async Task What_somebody_said_waits_until_a_program_says_that_it_has_read_as_far_as_that()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var (number, first, second) = (await Ask(work), Some.Id, Some.Id);
		await Say(emil, number, "What about the heron?", first, Games);

		(await Patch(new { tags = (string[])["heron"] })).ShouldBe((HttpStatusCode.OK, false));
		(await Patch(new { heard = "" })).ShouldBe((HttpStatusCode.Conflict, false));
		(await Patch(new { heard = first })).ShouldBe((HttpStatusCode.OK, true));
		await Say(emil, number, "And the frog?", second, Games);
		(await Patch(new { heard = first })).ShouldBe((HttpStatusCode.Conflict, false));
		(await Patch(new { heard = second })).ShouldBe((HttpStatusCode.OK, true));

		async Task<(HttpStatusCode, bool)> Patch(object what) => ((await work.PatchAsJsonAsync($"questions/{number}", what)).StatusCode, (await Question(work, number)).GetProperty("isHeard").GetBoolean());
	}

	[Test]
	public async Task A_line_of_nothing_but_spaces_gets_in_the_way_of_no_change()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		using var emil = await Emil(running);
		var was = await Settle(work, emil, "So far", "x", ("pond", "It is deep.\nIt is cold.", 0, "The pond"));
		var number = await Ask(work);
		await Suggest(work, number, "Warm", "She swims", ("pond", "It is deep.", was, null));
		await Settle(work, emil, "Wet", "x", ("pond", "It is deep.\n   \nIt is cold.\nIt is wet.", was, null));

		(await Say(emil, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);

		Text((await Pages(work)).Single(), "text").ShouldNotContain("cold");
	}

	private static async Task<Browser> Emil(Running running)
	{
		await running.Join("snail", "emil", "run");
		return await running.SignedIn("emil");
	}

	private static async Task<int> Ask(HttpClient work, object? what = null)
	{
		using var answer = await work.PostAsJsonAsync("questions", what ?? new { title = "Where does she sleep?", text = "Nobody says.", @as = "Triage" });
		answer.StatusCode.ShouldBe(HttpStatusCode.Created, await answer.Content.ReadAsStringAsync());
		return Number(await answer.Content.ReadFromJsonAsync<JsonElement>());
	}

	private static object Settles(string? why, params (string Name, string Text, int Was, string? Title)[] pages) => new { why, pages = pages.Select(static page => new { name = page.Name, text = page.Text, was = page.Was, title = page.Title }) };

	private static async Task Suggest(HttpClient work, int number, string title, string why, params (string Name, string Text, int Was, string? Title)[] pages)
	{
		using var answer = await work.PostAsJsonAsync($"questions/{number}/suggestions", new { title, text = why, settles = Settles(null, pages) });
		answer.StatusCode.ShouldBe(HttpStatusCode.Created, await answer.Content.ReadAsStringAsync());
	}

	/// <summary>Ask, suggest and say yes.</summary>
	/// <returns>The number of the decision.</returns>
	private static async Task<int> Settle(HttpClient work, HttpClient owner, string title, string why, params (string Name, string Text, int Was, string? Title)[] pages)
	{
		var number = await Ask(work);
		await Suggest(work, number, title, why, pages);
		(await Say(owner, number, "", Yes(1))).StatusCode.ShouldBe(HttpStatusCode.OK);
		return (await Question(work, number)).GetProperty("decisions")[0].GetInt32();
	}

	private static object Yes(int suggestion) => new { suggestion, version = 1, says = "yes" };

	private static Task<HttpResponseMessage> Say(HttpClient who, int number, string text, params object[] answers) => Say(who, number, text, Some.Id, Games, answers);

	private static Task<HttpResponseMessage> Say(HttpClient who, int number, string text, object answer, string below) => Say(who, number, text, Some.Id, below, answer);

	private static Task<HttpResponseMessage> Say(HttpClient who, int number, string text, string below) => Say(who, number, text, Some.Id, below);

	private static Task<HttpResponseMessage> Say(HttpClient who, int number, string text, string id, object answer) => Say(who, number, text, id, Games, answer);

	private static Task<HttpResponseMessage> Say(HttpClient who, int number, string text, string id, string below, params object[] answers) => who.PutAsJsonAsync($"{below}questions/{number}/thread/{id}", new { text, answers });

	private static async Task<JsonElement> Question(HttpClient work, int number) => await work.GetFromJsonAsync<JsonElement>($"questions/{number}");

	private static async Task<JsonElement> Decision(HttpClient work, int number) => await work.GetFromJsonAsync<JsonElement>($"decisions/{number}");

	private static async Task<IReadOnlyList<JsonElement>> Pages(HttpClient work) => (await work.GetFromJsonAsync<JsonElement[]>("settled"))!;

	private static List<int> Waiting(JsonElement question) => [.. question.GetProperty("suggestions").EnumerateArray().Where(static one => one.GetProperty("isWaiting").GetBoolean()).Select(Number)];

	private static int Number(JsonElement of) => of.GetProperty("number").GetInt32();

	private static string Text(JsonElement of, string name) => of.GetProperty(name).GetString()!;
}
