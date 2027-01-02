using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Groups;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Who gets which piece of work, and what it has to wait for.</summary>
public sealed class PieceTests
{
	[Test]
	public async Task Each_part_has_to_have_its_yes_first_and_still_has_to_hold()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await work.PutAsJsonAsync("plans/the-flood", new { was = 0, title = "The flood", text = "x", parts = (object[])[new { name = "the-dam", title = "The dam" }] })).EnsureSuccessStatusCode();
		(await Write(work, "dam", "ready", "Parts: the-flood/the-wall")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await Write(work, "dam", "ready", "Parts: the-dam")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		await Put(work, "dam", "ready", "Parts: the-flood/the-dam");

		(await Take(work)).ShouldBeNull();
		(await WaitsOf(work, "dam")).ShouldBe(["part"]);
		await Settle(running, "the-pond", "It is deep.");
		await Settle(running, "the-flood/the-dam", "It breaks.", goesBy: "the-pond");
		(await WaitsOf(work, "dam")).ShouldBeEmpty();
		await Settle(running, "the-pond", "It is shallow.");
		(await WaitsOf(work, "dam")).ShouldBe(["part"]);
		var last = (await work.GetFromJsonAsync<JsonElement[]>("decisions"))![^1].GetProperty("number").GetInt32();
		(await work.PutAsJsonAsync("plans/the-flood/parts/the-dam/checked", new { until = last })).EnsureSuccessStatusCode();
		(await Take(work)).ShouldBe("dam");
	}

	[Test]
	public async Task What_comes_after_something_begins_once_that_is_in_and_not_only_once_it_was_checked()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await Write(work, "room", "ready", "After: pictures")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await Write(work, "room", "ready", "After: 1001")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		var question = await Ask(work, new { title = "How deep?", text = "x" });
		await Put(work, "pictures", "ready");
		await Put(work, "room", "ready now", $"After: pictures, {question}");

		(await Take(work)).ShouldBe("pictures");
		(await WaitsOf(work, "room")).ShouldBe(["piece", "question"]);
		await State(work, "pictures", "fixed in 1a2b3c");
		(await WaitsOf(work, "room")).ShouldBe(["question"]);
		(await work.PutAsJsonAsync($"questions/{question}/closed", new { text = "It is" })).EnsureSuccessStatusCode();
		(await Take(work)).ShouldBe("room");
	}

	[Test]
	public async Task A_computer_gets_only_what_it_can_do_and_it_is_said_if_none_can()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "pictures", "ready", "Needs: Blender, a big screen");

		(await work.GetFromJsonAsync<JsonElement[]>("pieces"))![0].GetProperty("waits").EnumerateArray().Select(static wait => wait.GetProperty("text").GetString()).ShouldBe(["It needs blender, and no computer has said that it has that.", "It needs a big screen, and no computer has said that it has that."]);
		(await work.PutAsJsonAsync("computers/marsh", new { has = (string[])["blender", "a big screen"] })).EnsureSuccessStatusCode();
		await running.Close();
		await running.Open();
		(await WaitsOf(work, "pictures")).ShouldBeEmpty();

		(await Take(work, "reed")).ShouldBeNull();
		using (var refused = await work.PostAsJsonAsync("pieces/taken", new { folder = "a", computer = "reed", name = "pictures" }))
		{
			refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
			(await refused.Content.ReadAsStringAsync()).ShouldContain("marsh has.");
		}
		(await Take(work, "MARSH")).ShouldBe("pictures");
		(await work.DeleteAsync("computers/marsh")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await work.DeleteAsync("computers/marsh")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		(await work.PutAsJsonAsync("computers/marsh", new { has = (string[])["a, b"] })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task Of_many_that_ask_at_once_no_two_change_the_same_file()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		foreach (var name in (string[])["a", "b", "c"])
			await Put(work, $"heron-{name}", "ready", "Alone: heron drawing.blend, reed.png");
		foreach (var name in (string[])["a", "b"])
			await Put(work, $"toad-{name}", "ready", "Alone: toad.blend");

		var got = (await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Take(work)))).OfType<string>().ToList();

		got.Order().Select(static name => name.Split('-')[0]).ShouldBe(["heron", "toad"]);
		var heron = got.Single(static name => name.StartsWith("heron", StringComparison.Ordinal));
		(await WaitsOf(work, heron == "heron-a" ? "heron-b" : "heron-a")).ShouldBe(["alone", "alone"]);
		// It is done with the drawing, and goes on with the rest
		var text = (await Group(work, heron)).Text.Replace("heron drawing.blend, reed.png", "reed.png", StringComparison.Ordinal);
		(await work.PutAsync($"groups/{heron}?was={(await Group(work, heron)).Version}", new StringContent(text))).EnsureSuccessStatusCode();
		(await WaitsOf(work, heron == "heron-a" ? "heron-b" : "heron-a")).ShouldBe(["alone"]);
		await State(work, heron, "fixed in 1a2b3c");
		(await Take(work)).ShouldStartWith("heron");
	}

	[Test]
	public async Task What_is_urgent_comes_first_then_what_the_most_wait_for_and_then_the_oldest()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "old", "ready since 2027-01-01 10:00:00Z");
		await Put(work, "young", "ready since 2027-01-01 11:00:00Z");
		await Put(work, "first", "ready since 2027-01-01 12:00:00Z");
		await Put(work, "second", "ready", "After: first");
		await Put(work, "third", "ready", "After: second");
		await Put(work, "urgent", "ready now");
		await Put(work, "just-now", $"ready since {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z");

		foreach (var name in (string?[])["urgent", "first", "old", "young", null])
			(await Take(work)).ShouldBe(name);
		(await WaitsOf(work, "just-now")).ShouldBe(["time"]);
	}

	[Test]
	public async Task A_command_that_takes_one_by_itself_is_held_to_the_same()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "pictures", "ready", "Alone: heron.blend");
		await Put(work, "room", "ready", "After: pictures");
		await Put(work, "hat", "ready", "Alone: Heron.blend");
		await Put(work, "film", "ready", "Needs: gpu");
		(await work.PutAsJsonAsync("computers/marsh", new { has = (string[])["gpu"] })).EnsureSuccessStatusCode();

		await State(work, "pictures", "taken by fox on reed, 2027-01-01 10:00:00Z");
		foreach (var name in (string[])["room", "hat", "film"])
			(await TryState(work, name, "taken by fox on reed, 2027-01-01 10:00:00Z")).ShouldBe(HttpStatusCode.Conflict, name);
		await State(work, "film", "taken by fox on marsh, 2027-01-01 10:00:00Z");
		// What it builds already is nobody else's business, whatever is so since
		await State(work, "film", "taken by fox on reed, 2027-01-01 10:00:00Z");
	}

	[Test]
	public async Task Nothing_is_written_that_would_have_two_wait_for_each_other()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "a", "ready");
		await Put(work, "b", "ready", "After: a");
		await Put(work, "c", "ready", "After: b");
		(await Problem(await Write(work, "a", "ready", "After: c"))).ShouldBe("They would wait for each other, and none of them would ever be begun: a comes after c, c comes after b, b comes after a. One of those has to go.");

		// Whoever builds one finds out that something else has to be there first, and that wants what they have
		await Put(work, "heron", "taken by fox on reed, 2027-01-01 10:00:00Z", "Alone: heron.blend");
		await Put(work, "hat", "ready", "Alone: heron.blend");
		(await Problem(await Write(work, "heron", "taken by fox on reed, 2027-01-01 10:00:00Z", "Alone: heron.blend\nAfter: hat"))).ShouldEndWith("heron has to be done with heron.blend first, and let go of it.");
		(await Write(work, "heron", "taken by fox on reed, 2027-01-01 10:00:00Z", "After: hat")).EnsureSuccessStatusCode();

		// And by way of a question, from either end
		var question = await Ask(work, new { title = "Is it right?", text = "x", pieces = (string[])["c"] });
		(await Problem(await Write(work, "a", "ready", $"After: {question}"))).ShouldContain($"question {question} comes after c");
		var other = await Ask(work, new { title = "And this?", text = "x" });
		(await Write(work, "a", "ready", $"After: {other}")).EnsureSuccessStatusCode();
		(await work.PatchAsJsonAsync($"questions/{other}", new { pieces = (string[])["c"] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PatchAsJsonAsync($"questions/{other}", new { pieces = (string[])["heron"] })).EnsureSuccessStatusCode();
		(await work.PatchAsJsonAsync($"questions/{other}", new { pieces = (string[])["nothing"] })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task One_that_another_comes_after_does_not_just_vanish()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "a", "ready");
		await Put(work, "b", "ready", "After: a");

		(await work.DeleteAsync($"groups/a?was={(await Group(work, "a")).Version}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PutAsJsonAsync($"groups/a/closed?was={(await Group(work, "a")).Version}", new { text = "Nothing to do" })).EnsureSuccessStatusCode();
		(await Take(work)).ShouldBe("b");
	}

	[Test]
	public async Task One_that_a_question_comes_after_does_not_vanish_either()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "dam", "ready");
		var question = await Ask(work, new { title = "Is it too wide?", text = "x", pieces = (string[])["dam"] });

		(await work.DeleteAsync($"groups/dam?was={(await Group(work, "dam")).Version}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await State(work, "dam", "fixed in 1a2b3c");
		(await work.DeleteAsync($"groups/dam?was={(await Group(work, "dam")).Version}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await work.GetFromJsonAsync<JsonElement>($"questions/{question}")).GetProperty("pieces")[0].GetString().ShouldBe("dam");
	}

	[Test]
	public async Task Whether_something_is_right_now_never_holds_it_back_once_it_was_sent_back()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await running.Caller("trusted").PostAsync("bugs", Some.Bug());
		await Put(work, "pipes", "fixed in 1a2b3c", "Reports: 1001");
		await Put(work, "walls", "ready", "After: pipes");
		await Ask(work, new { title = "Is it right now?", text = "x", reports = (int[])[1001], pieces = (string[])["pipes"] });
		// This one comes after it as well, by way of another
		await Ask(work, new { title = "And the walls?", text = "x", reports = (int[])[1001], pieces = (string[])["walls"] });

		await State(work, "pipes", "ready");

		(await WaitsOf(work, "pipes")).ShouldBeEmpty();
		await Ask(work, new { title = "Which pipe?", text = "x", reports = (int[])[1001] });
		(await WaitsOf(work, "pipes")).ShouldBe(["question"]);
	}

	[Test]
	public async Task What_is_in_or_was_settled_may_come_back_and_still_nothing_waits_for_ever()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		await Put(work, "a", "fixed in 1a2b3c");
		await Put(work, "b", "ready", "After: a");
		(await Problem(await Write(work, "a", "fixed in 1a2b3c", "After: b"))).ShouldContain("a comes after b, b comes after a");

		var question = await Ask(work, new { title = "Is it right?", text = "x", pieces = (string[])["b"] });
		(await work.PutAsJsonAsync($"questions/{question}/closed", new { text = "It is" })).EnsureSuccessStatusCode();
		await Put(work, "a", "ready", $"After: {question}");
		(await work.DeleteAsync($"questions/{question}/closed")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Put(work, "a", "ready");
		(await work.DeleteAsync($"questions/{question}/closed")).EnsureSuccessStatusCode();
	}

	[Test]
	public async Task Whoever_builds_one_cannot_have_what_somebody_else_is_changing()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		const string Fox = "taken by fox on reed, 2027-01-01 10:00:00Z", Toad = "taken by toad on reed, 2027-01-01 10:00:00Z";
		await Put(work, "heron", Fox, "Alone: heron.blend");
		await Put(work, "hat", Toad);

		(await Problem(await Write(work, "hat", Toad, "Alone: Heron.blend"))).ShouldContain("Only one may change Heron.blend at a time, and heron does now.");
		await Put(work, "hat", Toad, "Alone: hat.png");
		await Put(work, "heron", Fox);
		await Put(work, "hat", Toad, "Alone: hat.png, heron.blend");
	}

	[Test]
	public async Task A_key_that_can_only_take_one_does_not_get_to_read_it()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var only = running.WithKey(await running.KeyWith("group"));
		await Put(work, "heron", "ready", "\nIt stands still");
		await Put(work, "hat", "ready", "After: heron");

		using var waits = await only.PostAsJsonAsync("pieces/taken", new { folder = "fox", computer = "reed", name = "hat" });
		(waits.StatusCode, await waits.Content.ReadAsStringAsync()).ShouldBe((HttpStatusCode.Conflict, ""));
		using var taken = await only.PostAsJsonAsync("pieces/taken", new { folder = "fox", computer = "reed" });
		(await taken.Content.ReadAsStringAsync()).ShouldBe($"{{\"group\":{{\"name\":\"heron\",\"version\":{(await Group(work, "heron")).Version}}}}}");
	}

	[Test]
	public async Task A_sentence_that_begins_with_such_a_word_is_none_of_those_lines()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await work.PutAsync("groups/heron?was=0", new StringContent("# heron\n\nState: ready\nReports: 1001\n\n## What is wrong\n\nAfter: the jump it stands still\nNeeds: a hat"))).EnsureSuccessStatusCode();
		(await Take(work)).ShouldBe("heron");
	}

	[Test]
	public async Task Whatever_is_still_to_be_said_about_one_holds_it_back()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		(await (await running.Caller("trusted").PostAsync("bugs", Some.Bug())).Content.ReadAsStringAsync()).ShouldBe("1001");
		await Put(work, "heron", "ready", "Reports: 1001");
		var question = await Ask(work, new { title = "Should it fly?", text = "x", reports = (int[])[1001] });
		(await WaitsOf(work, "heron")).ShouldBe(["question"]);
		(await work.PutAsync($"groups/heron?was={(await Group(work, "heron")).Version}", new StringContent("State: ready\nReports: 1001\n\n- **1001** (only half of it): It stands still"))).EnsureSuccessStatusCode();
		(await WaitsOf(work, "heron")).ShouldBeEmpty();
		(await work.PostAsJsonAsync("groups/heron/suggestions", new { text = "Let it fly" })).EnsureSuccessStatusCode();
		(await WaitsOf(work, "heron")).ShouldBe(["answer"]);
		(await emil.PutAsJsonAsync($"games/snail/groups/heron/suggestions/1/answer", new { version = (await work.GetFromJsonAsync<JsonElement>("groups/heron")).GetProperty("suggestions")[0].GetProperty("version").GetInt32(), says = "no" })).EnsureSuccessStatusCode();
		(await WaitsOf(work, "heron")).ShouldBe(["said"]);
		(await Take(work)).ShouldBeNull();
		question.ShouldBe(1002);
	}

	/// <summary>Write a piece of work, as it would be by itself.</summary>
	internal static async Task<HttpResponseMessage> Write(HttpClient work, string name, string state, string lines = "") =>
		await work.PutAsync($"groups/{name}?was={(await work.GetAsync($"groups/{name}") is { IsSuccessStatusCode: true } there ? (await there.Content.ReadFromJsonAsync<SharedGroup>())!.Version : 0)}", new StringContent($"State: {state}\n{lines}"));

	internal static async Task Put(HttpClient work, string name, string state, string lines = "")
	{
		using var answer = await Write(work, name, state, lines);
		answer.IsSuccessStatusCode.ShouldBeTrue($"{name}: {await answer.Content.ReadAsStringAsync()}");
	}

	/// <summary>Have one that is there get further, with all else as it is.</summary>
	internal static async Task State(HttpClient work, string name, string state) => (await TryState(work, name, state)).ShouldBe(HttpStatusCode.OK, $"{name} {state}");

	internal static async Task<HttpStatusCode> TryState(HttpClient work, string name, string state) => (await Write(work, name, state, (await Group(work, name)).Text.Split('\n', 2)[1])).StatusCode;

	internal static async Task<SharedGroup> Group(HttpClient work, string name)
	{
		var group = await work.GetFromJsonAsync<JsonElement>($"groups/{name}");
		return new SharedGroup(name, group.GetProperty("version").GetInt32(), group.GetProperty("text").GetString()!);
	}

	/// <summary>Ask for the next piece, and say which that was.</summary>
	internal static async Task<string?> Take(HttpClient work, string computer = "reed", string folder = "fox")
	{
		using var answer = await work.PostAsJsonAsync("pieces/taken", new { folder, computer });
		if (answer.StatusCode == HttpStatusCode.NoContent)
			return null;
		answer.StatusCode.ShouldBe(HttpStatusCode.OK);
		return (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("group").GetProperty("name").GetString();
	}

	internal static async Task<int> Ask(HttpClient work, object question)
	{
		using var answer = await work.PostAsJsonAsync("questions", question);
		answer.StatusCode.ShouldBe(HttpStatusCode.Created, await answer.Content.ReadAsStringAsync());
		return (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("number").GetInt32();
	}

	/// <summary>Have a page or a part of a plan say something, by a yes to that.</summary>
	internal static async Task Settle(Running running, string name, string text, string? goesBy = null)
	{
		using var work = running.Caller("work");
		using var ours = running.Caller("trusted");
		var page = name.Contains('/') ? (await work.GetFromJsonAsync<JsonElement>($"plans/{name.Split('/')[0]}")).GetProperty("parts").EnumerateArray().First(part => part.GetProperty("name").GetString() == name) is var part && part.TryGetProperty("page", out var its) ? its : (JsonElement?)null
			: await work.GetAsync($"settled/{name}") is { IsSuccessStatusCode: true } there ? await there.Content.ReadFromJsonAsync<JsonElement>() : null;
		var number = await Ask(work, new { title = "What of it?", text = "x" });
		(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { title = $"{name} {text}", text = "Because", settles = new { pages = (object[])[new { name, title = name, text, was = page?.GetProperty("version").GetInt32() ?? 0, goesBy = goesBy is null ? null : (string[])[goesBy] }] } })).EnsureSuccessStatusCode();
		(await ours.PutAsJsonAsync($"questions/{number}/thread/{Some.Id}", new { answers = (object[])[new { suggestion = 1, version = 1, says = "yes" }] })).EnsureSuccessStatusCode();
	}

	private static async Task<IEnumerable<string?>> WaitsOf(HttpClient work, string name) =>
		(await work.GetFromJsonAsync<JsonElement[]>("pieces"))!.Single(piece => piece.GetProperty("name").GetString() == name) is var piece && piece.TryGetProperty("waits", out var waits) ? waits.EnumerateArray().Select(static wait => wait.GetProperty("for").GetString()).ToList() : [];

	private static async Task<string> Problem(HttpResponseMessage answer)
	{
		answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		return (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems")[0].GetString()!;
	}
}
