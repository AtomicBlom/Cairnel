using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Several bug reports about one thing: one of them stands for the others.</summary>
public sealed class SameTests
{
	[Test]
	public async Task A_report_goes_to_the_one_that_stands_for_it_and_takes_along_those_that_it_stood_for()
	{
		await using var running = await Running.Start();
		await Reported(running, "send", 4);
		using var work = running.Caller("work");

		(await work.PutAsync("bugs/1002/same-as/1001", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await work.PutAsync("bugs/1003/same-as/1002", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await SameAs(work)).ShouldBe([(1001, null), (1002, 1001), (1003, 1001), (1004, null)]);

		(await work.PutAsync("bugs/1001/same-as/1004", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await SameAs(work)).ShouldBe([(1001, 1004), (1002, 1004), (1003, 1004), (1004, null)]);

		await running.Close();
		await running.Open();
		(await work.DeleteAsync("bugs/1002/same-as")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await SameAs(work)).ShouldBe([(1001, 1004), (1002, null), (1003, 1004), (1004, null)]);
	}

	[Test]
	[Arguments("1001/same-as/1001")]
	[Arguments("1001/same-as/1002")]
	[Arguments("1001/same-as/1009")]
	[Arguments("1002/same-as/1002")]
	public async Task It_is_the_same_as_another_or_as_none(string path)
	{
		await using var running = await Running.Start();
		await Reported(running, "send", 2);
		using var work = running.Caller("work");
		await work.PutAsync("bugs/1002/same-as/1001", null);

		(await work.PutAsync($"bugs/{path}", null)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

		(await SameAs(work)).ShouldBe([(1001, null), (1002, 1001)]);
		(await work.PutAsync("bugs/1009/same-as/1001", null)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		(await work.DeleteAsync("bugs/1009/same-as")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task What_somebody_vouches_for_never_waits_for_what_a_stranger_wrote()
	{
		await using var running = await Running.Start();
		await Reported(running, "send", 1);
		await Reported(running, "trusted", 1);
		using var work = running.Caller("work");

		(await work.PutAsync("bugs/1002/same-as/1001", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.PutAsync("bugs/1001/same-as/1002", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

		// It is still what a stranger wrote
		(await work.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("isVouchedFor").GetBoolean().ShouldBeFalse();
		(await work.PutAsJsonAsync("bugs/1001/closed", new { text = "It is the same" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await work.DeleteAsync("bugs/1001")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	[Test]
	public async Task Those_that_are_the_same_go_when_the_one_that_stands_for_them_does()
	{
		await using var running = await Running.Start();
		await Reported(running, "trusted", 1);
		await Reported(running, "send", 2);
		using var work = running.Caller("work");
		await work.PutAsync("bugs/1002/same-as/1001", null);
		(await work.PutAsJsonAsync("bugs/1001/closed", new { text = "She walks round the wall" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		await running.Close();
		var path = running.InGame("bugs", "1001", "bug.json");
		var said = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
		said["closed"]!["when"] = DateTime.UtcNow.AddDays(-31).ToString("O");
		await File.WriteAllTextAsync(path, said.ToJsonString());
		await running.Open();

		(await SameAs(work)).ShouldBe([(1003, null)]);
		Directory.EnumerateDirectories(running.InGame("bugs")).Select(Path.GetFileName).ShouldBe(["1003"]);
	}

	[Test]
	public async Task Those_that_were_the_same_as_one_that_is_thrown_away_are_by_themselves_again()
	{
		await using var running = await Running.Start();
		await Reported(running, "trusted", 1);
		await Reported(running, "send", 1);
		using var work = running.Caller("work");
		await work.PutAsync("bugs/1002/same-as/1001", null);

		(await work.DeleteAsync("bugs/1001")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		(await SameAs(work)).ShouldBe([(1002, null)]);
	}

	[Test]
	public async Task One_that_is_not_right_yet_is_by_itself_again_even_if_the_other_is_closed()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		await Reported(running, "trusted", 2);
		using var work = running.Caller("work");
		await work.PutAsync("bugs/1002/same-as/1001", null);
		await work.PutAsJsonAsync("bugs/1001/closed", new { text = "She walks round the wall" });

		using var emil = await running.SignedIn("emil");
		(await emil.PostAsJsonAsync("games/snail/bugs/1002/objections", new { text = "That was another heron" })).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await SameAs(work)).ShouldBe([(1001, null), (1002, null)]);
	}

	private static async Task Reported(Running running, string key, int many)
	{
		using var player = running.Caller(key);
		for (var i = 0; i < many; i++)
			(await player.PostAsync("bugs", Some.Bug(text: "The heron stands in the wall"))).EnsureSuccessStatusCode();
	}

	private static async Task<List<(int Number, int? SameAs)>> SameAs(HttpClient work) => [.. (await work.GetFromJsonAsync<JsonElement[]>("bugs"))!.Select(static bug => (bug.GetProperty("number").GetInt32(), bug.TryGetProperty("sameAs", out var same) ? same.GetInt32() : (int?)null))];
}
