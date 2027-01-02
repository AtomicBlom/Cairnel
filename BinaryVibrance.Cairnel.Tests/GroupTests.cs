using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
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
		var path = running.Inside("groups");
		var old = new GroupStore(path).Put("heron", 0, "State: ready").ShouldNotBeNull();

		var store = new GroupStore(path);
		var there = store.All().ShouldHaveSingleItem();
		(there with { Steps = null }).ShouldBe(old with { Steps = null });
		there.Steps.ShouldBe(old.Steps);
		store.Delete("heron", old.Version).ShouldBeTrue();
		store = new GroupStore(path);
		store.All().ShouldBeEmpty();
		store.Put("heron", 0, "State: gathering").ShouldNotBeNull().Version.ShouldNotBe(old.Version);
		store.Put("heron", old.Version, "State: taken").ShouldBeNull();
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
		(await Put(work, "State: fixed in 1a2b3c", was: 40)).ShouldBe(42);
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
		(await work.PutAsync($"groups/heron?was={version}&heard=true", new StringContent("State: gathering"))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await Heron(work)).GetProperty("isHeard").GetBoolean().ShouldBeTrue();

		static Task<HttpResponseMessage> Answer(HttpClient who, string below, string says) => who.PutAsJsonAsync($"{below}groups/heron/thread/{Some.Id}", new { answers = (object[])[new { suggestion = 1, version = 1, says }] });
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
