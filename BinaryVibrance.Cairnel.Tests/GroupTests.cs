using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Groups;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class GroupTests
{
	private const string Games = "games/snail/";

	[Test]
	public async Task Of_two_that_want_the_same_group_only_one_gets_it()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		var version = await Put(work, "State: ready");

		var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(who => Write(work, $"State: taken by {who}", version)));

		answers.Count(static answer => answer.StatusCode == HttpStatusCode.OK).ShouldBe(1);
		answers.Count(static answer => answer.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
		(await Write(work, "State: gathering", was: 0)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task A_group_outlasts_the_server_and_one_begun_again_is_not_taken_for_the_old_one()
	{
		await using var running = await Running.Start();
		var old = Open(running).Put("heron", 0, "State: ready").Group.ShouldNotBeNull();

		var store = Open(running);
		var there = store.All().ShouldHaveSingleItem();
		(there with { Steps = null }).ShouldBe(old with { Steps = null });
		there.Steps.ShouldBe(old.Steps);
		store.Delete("heron", old.Version, by: null).ShouldBe(Hindrance.None);
		store = Open(running);
		store.All().ShouldBeEmpty();
		store.Put("heron", 0, "State: gathering").Group.ShouldNotBeNull().Version.ShouldNotBe(old.Version);
		store.Put("heron", old.Version, "State: taken").Hindrance.ShouldBe(Hindrance.Outdated);
	}

	[Test]
	public async Task Groups_that_were_kept_in_one_file_are_all_still_there()
	{
		await using var running = await Running.Start();
		await running.Close();
		var old = running.InGame("groups.json");
		await File.WriteAllTextAsync(old, """{"last":41,"groups":[{"name":"con","version":7,"text":"State: ready"},{"name":"heron","version":40,"text":"State: taken by somebody\nReports: 1001"}]}""");
		await running.Open();
		using var work = running.Caller("work");

		(await work.GetStringAsync("groups")).ShouldBe("""[{"name":"con","version":7,"text":"State: ready"},{"name":"heron","version":40,"text":"State: taken by somebody\nReports: 1001"}]""");
		File.Exists(old).ShouldBeFalse();
		(await Put(work, "State: taken by somebody\nReports: 1001, 1002", was: 40)).ShouldBe(42);
		// Nobody knows when it got that far
		(await Heron(work)).TryGetProperty("steps", out _).ShouldBeFalse();
		await Put(work, "State: fixed in 1a2b3c", was: 42);
		(await Heron(work)).GetProperty("steps").GetArrayLength().ShouldBe(1);
	}

	[Test]
	[Arguments("..%2Fkeys")]
	[Arguments("Heron")]
	[Arguments("heron.md")]
	// What everybody has read is under this one
	[Arguments("read")]
	public async Task A_group_is_called_nothing_that_could_be_something_else(string name)
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await work.PutAsync($"groups/{name}?was=0", new StringContent("x"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task A_group_is_talked_about_and_decided_as_a_report_is()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		await running.Join("snail", "emil", "run");
		await running.Join("snail", "dora", "sort");
		using var emil = await running.SignedIn("emil");
		using var dora = await running.SignedIn("dora");
		var version = await Put(work, "State: ready\nReports: 1001");
		(await work.PutAsJsonAsync($"groups/heron/thread/{Some.Id}", new { text = "1002 looks as if it belonged here", @as = "Triage" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await work.PostAsJsonAsync("groups/heron/suggestions", new { text = "Let it wait until the pond is done", @as = "Triage" })).StatusCode.ShouldBe(HttpStatusCode.Created);
		var asked = (await Heron(work)).GetProperty("suggestions")[0].GetProperty("version").GetInt32();

		foreach (var (who, below) in ((HttpClient, string)[])[(work, ""), (dora, Games)])
			(await Answer(who, below, "yes")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
		(await Answer(emil, Games, "yes")).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();

		var group = await Heron(work);
		// Nothing that is said makes it another version, as whoever writes the text has nothing new to look at
		group.GetProperty("version").GetInt32().ShouldBe(version);
		group.GetProperty("thread").EnumerateArray().Select(static one => one.GetProperty("who").GetString()).ShouldBe(["Triage", "emil"]);
		var suggestion = group.GetProperty("suggestions")[0];
		(suggestion.GetProperty("isWaiting").GetBoolean(), suggestion.GetProperty("answer").GetProperty("says").GetString()).ShouldBe((false, "yes"));
		group.GetProperty("isHeard").GetBoolean().ShouldBeFalse();
		// Whoever fixes it goes on writing in it without knowing of that
		version = await Put(work, "State: taken by somebody\nReports: 1001", version);
		(await Heron(work)).GetProperty("isHeard").GetBoolean().ShouldBeFalse();
		(await work.PutAsync($"groups/heron?was={version}&heard={group.GetProperty("thread")[1].GetProperty("id").GetString()}", new StringContent("State: gathering"))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Heron(work)).GetProperty("isHeard").GetBoolean().ShouldBeTrue();

		Task<HttpResponseMessage> Answer(HttpClient who, string below, string says) => who.PutAsJsonAsync($"{below}groups/heron/thread/{Some.Id}", new { answers = (object[])[new { suggestion = 1, version = asked, says }] });
	}

	[Test]
	public async Task A_group_that_is_closed_is_kept_aside_and_can_be_begun_again()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		var version = await Put(work, "State: taken by somebody");
		await work.PutAsJsonAsync($"groups/heron/thread/{Some.Id}", new { text = "The pond is part of it" });
		version = await Put(work, "State: fixed in 1a2b3c", version);

		(await Close(version - 1)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Close(version)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Close(version)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		(await work.GetStringAsync("groups")).ShouldBe("[]");
		(await work.GetFromJsonAsync<JsonElement[]>("groups?all=true"))!.ShouldHaveSingleItem().GetProperty("closed").GetProperty("why").GetString().ShouldBe("It wades again");
		(await work.PostAsJsonAsync("groups/heron/suggestions", new { text = "Let it fly" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		// Whoever had it before that doesn't open it by writing in it, and somebody who begins one of that name does
		(await Write(work, "State: taken by somebody", version)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Put(work, "State: gathering");
		(await work.GetFromJsonAsync<JsonElement[]>("groups"))!.ShouldHaveSingleItem();
		var group = await Heron(work);
		group.TryGetProperty("closed", out _).ShouldBeFalse();
		group.GetProperty("thread").GetArrayLength().ShouldBe(1);
		group.GetProperty("steps").EnumerateArray().Select(static step => step.GetProperty("state").GetString()).ShouldBe(["taken by somebody", "fixed in 1a2b3c", "closed", "gathering"]);

		Task<HttpResponseMessage> Close(int was) => work.PutAsJsonAsync($"groups/heron/closed?was={was}", new { text = "It wades again" });
	}

	[Test]
	public async Task A_group_that_was_closed_goes_after_a_month()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		foreach (var name in (string[])["heron", "pond", "reed"])
			await Put(work, "State: fixed", name: name);
		await work.PutAsJsonAsync("groups/heron/closed?was=1", new { text = "Done" });
		await work.PutAsJsonAsync("groups/pond/closed?was=2", new { text = "Done" });
		await running.Close();
		var path = running.InGame("groups", "of-heron", "group.json");
		var said = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
		said["closed"]!["when"] = DateTime.UtcNow.AddDays(-31).ToString("O");
		await File.WriteAllTextAsync(path, said.ToJsonString());
		await running.Open();

		(await work.GetFromJsonAsync<SharedGroup[]>("groups?all=true"))!.Select(static group => group.Name).ShouldBe(["pond", "reed"]);
		(await work.GetAsync("groups/heron")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task How_far_somebody_has_read_about_a_group_is_kept_until_it_is_gone()
	{
		await using var running = await Running.WithGitHub();
		using var work = running.Caller("work");
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		await Put(work, "State: ready");
		await Put(work, "State: ready", name: "pond");

		await Read("heron", HttpStatusCode.NoContent);
		await Read("reed", HttpStatusCode.NotFound);
		(await emil.GetStringAsync($"{Games}groups/read")).ShouldBe("""{"heron":"2027-01-02T03:04:05Z"}""");

		(await work.DeleteAsync("groups/heron?was=1")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		await Read("pond", HttpStatusCode.NoContent);
		(await emil.GetStringAsync($"{Games}groups/read")).ShouldBe("""{"pond":"2027-01-02T03:04:05Z"}""");

		async Task Read(string name, HttpStatusCode expected) => (await emil.PutAsJsonAsync($"{Games}groups/{name}/read", new { until = "2027-01-02T03:04:05Z" })).StatusCode.ShouldBe(expected);
	}

	[Test]
	public async Task One_begun_again_that_was_closed_keeps_what_there_is_of_it_when_others_make_way()
	{
		await using var running = await Running.Start();
		var store = Open(running);
		var large = new string('x', GroupStore.MostOfOne - 200);
		foreach (var name in (string[])["heron", "pond"])
			store.Close(name, store.Put(name, 0, $"State: ready\n{large}").Group!.Version, by: null, "Done").Group.ShouldNotBeNull();
		// As many as there is room for with those two
		for (var i = 0; i < 126; i++)
			store.Put($"reed-{i}", 0, large).Group.ShouldNotBeNull();

		store.Put("heron", 0, $"State: gathering\n{large}").Group.ShouldNotBeNull().Steps.ShouldNotBeNull().Select(static step => step.State).ShouldBe(["ready", "closed", "gathering"]);
		store.Find("pond").ShouldBeNull();
		store.Put("reed-0", 1, large).Hindrance.ShouldBe(Hindrance.Outdated);
		store.Put("rush", 0, large + large).Hindrance.ShouldBe(Hindrance.NoRoom);
	}

	[Test]
	public async Task A_yes_is_only_for_what_somebody_saw_and_not_for_what_has_its_name_since()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		using var owners = running.Caller("trusted");
		var version = await Put(work, "State: ready");
		var seen = await Suggest("Make the heron slower");
		(await work.DeleteAsync($"groups/heron?was={version}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		await Put(work, "State: ready");
		var other = await Suggest("Drain the pond");

		(await Yes(seen)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Heron(work)).TryGetProperty("thread", out _).ShouldBeFalse();
		(await Yes(other)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		async Task<int> Suggest(string text)
		{
			var suggestion = await (await work.PostAsJsonAsync("groups/heron/suggestions", new { text })).Content.ReadFromJsonAsync<JsonElement>();
			suggestion.GetProperty("number").GetInt32().ShouldBe(1);
			return suggestion.GetProperty("version").GetInt32();
		}
		Task<HttpResponseMessage> Yes(int version) => owners.PutAsJsonAsync($"groups/heron/thread/{Some.Id}", new { answers = (object[])[new { suggestion = 1, version, says = "yes" }] });
	}

	[Test]
	public async Task What_a_stranger_reported_gets_no_further_in_a_group_than_by_itself()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		using var owners = running.Caller("trusted");
		using var anybody = running.Caller("send");
		(await anybody.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await Write(work, "State: ready\nReports: 1001", was: 0)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		// Somebody who has signed in can, and even then no key decides about it
		(await emil.PutAsync($"{Games}groups/heron?was=0", new StringContent("State: ready\nReports: 1001, 1002"))).StatusCode.ShouldBe(HttpStatusCode.OK);
		var version = (await (await work.PostAsJsonAsync("groups/heron/suggestions", new { text = "Let it fly" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetInt32();
		var refused = await Yes();
		refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("needsConfirming").GetBoolean().ShouldBeTrue();
		(await emil.PutAsync($"{Games}bugs/1001/confirmed", null)).EnsureSuccessStatusCode();
		(await Yes()).IsSuccessStatusCode.ShouldBeTrue();

		Task<HttpResponseMessage> Yes() => owners.PutAsJsonAsync("groups/heron/suggestions/1/answer", new { version, says = "yes" });
	}

	[Test]
	public async Task What_somebody_says_is_not_lost_because_a_program_had_not_read_it()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		var version = await Put(work, "State: ready");
		var (first, last) = (await Say("Make it slower"), await Say("No, leave it as it is"));

		// It has only read the first of them
		(await work.PutAsync($"groups/heron?was={version}&heard={first}", new StringContent("State: gathering"))).EnsureSuccessStatusCode();
		var heron = await Heron(work);
		heron.GetProperty("isHeard").GetBoolean().ShouldBeFalse();
		version = heron.GetProperty("version").GetInt32();
		foreach (var heard in (string[])["", $"&heard={first}"])
		{
			var refused = await Close(heard);
			refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
			(await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isHeard").GetBoolean().ShouldBeFalse();
			(await work.DeleteAsync($"groups/heron?was={version}{heard}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		}
		(await Close($"&heard={last}")).EnsureSuccessStatusCode();

		async Task<Guid> Say(string text)
		{
			var id = Guid.NewGuid();
			(await emil.PutAsJsonAsync($"{Games}groups/heron/thread/{id}", new { text })).EnsureSuccessStatusCode();
			return id;
		}
		Task<HttpResponseMessage> Close(string heard) => work.PutAsJsonAsync($"groups/heron/closed?was={version}{heard}", new { text = "Done" });
	}

	[Test]
	public async Task Nothing_is_said_about_a_closed_group_as_nobody_would_hear_it()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		using var work = running.Caller("work");
		var version = await Put(work, "State: fixed");
		var id = Guid.NewGuid();
		(await Say(id)).StatusCode.ShouldBe(HttpStatusCode.OK);
		// Whoever signs in knows what they said themselves
		(await emil.PutAsJsonAsync($"{Games}groups/heron/closed?was={version}", new { text = "Done" })).EnsureSuccessStatusCode();

		(await Say(Guid.NewGuid())).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Say(id)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await emil.DeleteAsync($"{Games}groups/heron/thread/{id}")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await Heron(work)).GetProperty("thread").GetArrayLength().ShouldBe(1);

		Task<HttpResponseMessage> Say(Guid id) => emil.PutAsJsonAsync($"{Games}groups/heron/thread/{id}", new { text = "It is fine now" });
	}

	private static GroupStore Open(Running running) => new(running.Inside("groups"), new BugStore(running.Inside("bugs"), static () => 1 << 20));

	private static Task<HttpResponseMessage> Write(HttpClient work, string text, int was, string name = "heron") => work.PutAsync($"groups/{name}?was={was}", new StringContent(text));

	// What version it is then
	private static async Task<int> Put(HttpClient work, string text, int was = 0, string name = "heron")
	{
		using var answer = await Write(work, text, was, name);
		answer.StatusCode.ShouldBe(HttpStatusCode.OK);
		return (await answer.Content.ReadFromJsonAsync<SharedGroup>())!.Version;
	}

	private static Task<JsonElement> Heron(HttpClient work) => work.GetFromJsonAsync<JsonElement>("groups/heron");
}
