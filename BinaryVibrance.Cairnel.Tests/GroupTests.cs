using System.Net;
using System.Net.Http.Json;
using BinaryVibrance.Cairnel.Server.Groups;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class GroupTests
{
	[Test]
	public async Task Of_two_that_want_the_same_group_only_one_gets_it()
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		var made = await Put("State: ready", was: 0);
		made.StatusCode.ShouldBe(HttpStatusCode.OK);
		var version = (await made.Content.ReadFromJsonAsync<SharedGroup>())!.Version;

		var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(who => Put($"State: taken by {who}", version)));

		answers.Count(static answer => answer.StatusCode == HttpStatusCode.OK).ShouldBe(1);
		answers.Count(static answer => answer.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
		(await Put("State: gathering", was: 0)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

		Task<HttpResponseMessage> Put(string text, int was) => work.PutAsync($"groups/heron?was={was}", new StringContent(text));
	}

	[Test]
	public async Task A_group_outlasts_the_server_and_one_begun_again_is_not_taken_for_the_old_one()
	{
		await using var running = await Running.Start();
		var path = running.Inside("groups.json");
		var old = new GroupStore(path).Put("heron", 0, "State: ready").ShouldNotBeNull();

		var store = new GroupStore(path);
		store.All().ShouldBe([old]);
		store.Delete("heron", old.Version).ShouldBeTrue();
		store = new GroupStore(path);
		store.Put("heron", 0, "State: gathering").ShouldNotBeNull().Version.ShouldNotBe(old.Version);
		store.Put("heron", old.Version, "State: taken").ShouldBeNull();
	}

	[Test]
	[Arguments("..%2Fkeys")]
	[Arguments("Heron")]
	[Arguments("heron.md")]
	public async Task A_group_is_called_nothing_that_could_be_another_file(string name)
	{
		await using var running = await Running.Start();
		using var work = running.Caller("work");
		(await work.PutAsync($"groups/{name}?was=0", new StringContent("x"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}
}
