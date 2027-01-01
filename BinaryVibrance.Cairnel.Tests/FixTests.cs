using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What was done about a bug report: how it is shown, and what happens to the report after that.</summary>
public sealed class FixTests
{
	private static byte[] Film { get; } = [0, 0, 0, 0x18, .. "ftypisom"u8, .. "the heron walks"u8];

	[Test]
	public async Task A_fix_is_shown_with_its_report_and_a_film_of_it_plays_from_anywhere()
	{
		await using var running = await Running.Start();
		using var work = await Reported(running);

		var shown = await work.PostAsync("bugs/1001/evidence", Fixed("She walks round the wall, and her steps are quieter", ("after.png", Some.Png), ("after.mp4", Film), ("steps.ogg", "OggS, and then steps"u8.ToArray()), ("steps.wav", "RIFF1234WAVE"u8.ToArray()), ("notes.html", "<b>"u8.ToArray())));

		shown.StatusCode.ShouldBe(HttpStatusCode.Created);
		var finding = (await work.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("evidence")[0].GetProperty("finding");
		(finding.GetProperty("outcome").GetString(), finding.GetProperty("text").GetString(), finding.GetProperty("version").GetString()).ShouldBe(("fixed", "She walks round the wall, and her steps are quieter", "0.3"));
		var types = new List<string?>();
		foreach (var file in Enumerable.Range(1, 5))
			types.Add((await work.GetAsync($"bugs/1001/evidence/1/files/{file}")).Content.Headers.ContentType?.MediaType);
		types.ShouldBe(["image/png", "video/mp4", "audio/ogg", "audio/wav", "application/octet-stream"]);

		using var piece = new HttpRequestMessage(HttpMethod.Get, "bugs/1001/evidence/1/files/2") { Headers = { Range = new RangeHeaderValue(12, 14) } };
		using var some = await work.SendAsync(piece);
		(some.StatusCode, await some.Content.ReadAsStringAsync()).ShouldBe((HttpStatusCode.PartialContent, "the"));
	}

	[Test]
	public async Task A_film_that_is_too_long_is_turned_away_and_nothing_of_it_is_kept()
	{
		await using var running = await Running.Start();
		using var work = await Reported(running);

		var answer = await work.PostAsync("bugs/1001/evidence", Fixed("She walks", ("after.mp4", [.. Film, .. new byte[20 << 20]])));

		answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await answer.Content.ReadAsStringAsync()).ShouldContain("20 MB");
		(await work.GetFromJsonAsync<JsonElement>("bugs/1001")).TryGetProperty("evidence", out _).ShouldBeFalse();
		Directory.EnumerateDirectories(running.InGame("bugs")).Select(Path.GetFileName).ShouldBe(["1001"]);
		(await work.PostAsync("bugs/1001/evidence", Fixed("She walks", ("after.mp4", [.. Film, .. new byte[(20 << 20) - Film.Length]])))).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task One_that_is_closed_is_still_there_for_a_month()
	{
		await using var running = await Running.Start();
		using var work = await Reported(running, 2);

		(await work.PutAsJsonAsync("bugs/1001/closed", new { text = "" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await work.PutAsJsonAsync("bugs/1003/closed", new { text = "There is none" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
		foreach (var number in (int[])[1001, 1002])
			(await work.PutAsJsonAsync($"bugs/{number}/closed", new { text = "She walks round the wall" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		// The first word is the one that stands
		await work.PutAsJsonAsync("bugs/1002/closed", new { text = "Something else" });
		(await work.GetFromJsonAsync<JsonElement>("bugs/1002")).GetProperty("closed").GetProperty("why").GetString().ShouldBe("She walks round the wall");

		await running.Close();
		ClosedAt(running, 1001, DateTime.UtcNow.AddDays(-31));
		ClosedAt(running, 1002, DateTime.UtcNow.AddDays(-29));
		await running.Open();

		(await work.GetFromJsonAsync<JsonElement[]>("bugs"))!.Select(static bug => bug.GetProperty("number").GetInt32()).ShouldBe([1002]);
		Directory.Exists(running.InGame("bugs", "1001")).ShouldBeFalse();
	}

	[Test]
	public async Task Whoever_runs_the_game_can_say_that_it_is_not_right_yet_and_then_it_is_open_again()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "emil", "run");
		await running.Join("snail", "dora", "sort");
		using var work = await Reported(running);
		await work.PutAsJsonAsync("bugs/1001/closed", new { text = "She walks round the wall" });

		using var dora = await running.SignedIn("dora");
		(await dora.PostAsJsonAsync("games/snail/bugs/1001/objections", new { text = "I don't like it" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		(await work.PostAsJsonAsync("bugs/1001/objections", new { text = "I don't like it" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		using var emil = await running.SignedIn("emil");
		(await emil.PostAsJsonAsync("games/snail/bugs/1001/objections", new { text = " " })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await emil.PostAsJsonAsync("games/snail/bugs/1001/objections", new { text = "She stands in the other wall now" })).StatusCode.ShouldBe(HttpStatusCode.Created);

		await running.Close();
		await running.Open();
		var bug = await work.GetFromJsonAsync<JsonElement>("bugs/1001");
		bug.TryGetProperty("closed", out _).ShouldBeFalse();
		var objection = bug.GetProperty("objections").EnumerateArray().ShouldHaveSingleItem();
		(objection.GetProperty("text").GetString(), objection.GetProperty("by").GetString()).ShouldBe(("She stands in the other wall now", "emil"));
	}

	[Test]
	public async Task A_program_closes_nothing_that_nobody_vouches_for()
	{
		await using var running = await Running.Start();
		using var stranger = running.Caller("send");
		await stranger.PostAsync("bugs", Some.Bug());
		using var work = running.Caller("work");
		(await work.PutAsJsonAsync("bugs/1001/closed", new { text = "It says so" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await stranger.PutAsJsonAsync("bugs/1001/closed", new { text = "It says so" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
	}

	[Test]
	public async Task Those_that_are_closed_make_way_for_a_new_one_and_those_that_are_open_never_do()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail", room = new { bugs = 1 } })).EnsureSuccessStatusCode();
		using var ours = running.Caller("trusted");
		using var work = running.Caller("work");
		for (var i = 0; i < 3; i++)
			(await ours.PostAsync("bugs", Large())).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await ours.PostAsync("bugs", Large())).StatusCode.ShouldBe(HttpStatusCode.InsufficientStorage);

		await work.PutAsJsonAsync("bugs/1002/closed", new { text = "Done" });
		await work.PutAsJsonAsync("bugs/1001/closed", new { text = "Done" });
		using var stranger = running.Caller("send");
		(await stranger.PostAsync("bugs", Large())).StatusCode.ShouldBe(HttpStatusCode.InsufficientStorage);
		(await ours.PostAsync("bugs", Large())).StatusCode.ShouldBe(HttpStatusCode.Created);

		// The one that was closed first went, and no more than had to
		(await work.GetFromJsonAsync<JsonElement[]>("bugs"))!.Select(static bug => bug.GetProperty("number").GetInt32()).ShouldBe([1001, 1003, 1004]);

		static MultipartFormDataContent Large() => Some.Bug(files: [("screen.png", [.. Some.Png, .. new byte[300 << 10]])]);
	}

	/// <summary>Have some bug reports there that may be acted on.</summary>
	/// <returns>Somebody who does that.</returns>
	private static async Task<HttpClient> Reported(Running running, int many = 1)
	{
		using var ours = running.Caller("trusted");
		for (var i = 0; i < many; i++)
			(await ours.PostAsync("bugs", Some.Bug(text: "The heron stands in the wall"))).EnsureSuccessStatusCode();
		return running.Caller("work");
	}

	private static MultipartFormDataContent Fixed(string text, params (string Name, byte[] What)[] files)
	{
		var form = new MultipartFormDataContent { { Example.Json(JsonSerializer.Serialize(new { outcome = "fixed", text, version = "0.3" })), "finding" } };
		foreach (var (name, what) in files)
			form.Add(new ByteArrayContent(what), "file", name);
		return form;
	}

	// As the clock of the server can't be turned
	private static void ClosedAt(Running running, int number, DateTime when)
	{
		var path = running.InGame("bugs", $"{number}", "bug.json");
		var said = JsonNode.Parse(File.ReadAllText(path))!;
		said["closed"]!["when"] = when.ToString("O");
		File.WriteAllText(path, said.ToJsonString());
	}
}
