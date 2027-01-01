using System.Text.Json;
using System.Text.Json.Nodes;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Everything that was played, as whoever counts it has it.</summary>
public sealed class CountedTests
{
	[Test]
	public async Task Each_session_has_the_lines_that_fit_its_version_and_says_nothing_of_whose_copy_it_is()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		var copy = Some.Id;
		var (known, unknown) = (Some.Id, Some.Id);
		await Play(running, known, Some.First(known, copy), """{"event":"at","time":1,"piece":"pond","x":1,"y":2}""", """{"event":"dance","time":2}""", """{"event":"at","time":3,"piece":"wall"}""");
		await Play(running, unknown, Some.First(unknown, copy, "9.9"), """{"event":"at","time":1,"piece":"pond"}""");

		var lines = await Counted(running, "0.2");

		lines.Select(static line => line.GetRawText().Contains("\"event\"") ? "event" : line.TryGetProperty("session", out _) ? "session" : "version").ShouldBe(["version", "session", "event", "event", "version", "session"]);
		(lines[0].GetProperty("isKnown").GetBoolean(), lines[4].GetProperty("isKnown").GetBoolean()).ShouldBe((true, false));
		(lines[1].GetProperty("session").GetInt32(), lines[1].GetProperty("id").GetString(), lines[1].GetProperty("aside").GetInt32()).ShouldBe((1, known, 1));
		lines[1].GetProperty("player").GetString().ShouldBe(lines[5].GetProperty("player").GetString());
		lines.ShouldAllBe(line => !line.GetRawText().Contains(copy));
	}

	[Test]
	public async Task It_says_what_was_something_else_in_the_version_that_was_played()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		using var maker = running.Caller("version");
		// The toad's letter has another name now, the heron is easier, there is a letter more, and a fight means something else
		var things = JsonNode.Parse(Example.Files[0])!.AsArray();
		(things[0]!["name"], things[0]!["was"], things[2]!["revision"]) = ("for-mr-toad", "for-the-toad", 3);
		things.Add(JsonNode.Parse("""{ "kind": "letter", "name": "for-the-rain", "title": "A letter for the rain" }"""));
		var file = JsonSerializer.SerializeToUtf8Bytes(things);
		(await maker.PutAsync($"files/{Example.HashOf(file)}", new ByteArrayContent(file))).EnsureSuccessStatusCode();
		var version = JsonNode.Parse(Example.Version)!;
		(version["things"], version["events"]!["fight"]!["means"]) = (Example.HashOf(file), 2);
		(await maker.PutAsync("versions/0.3", Example.Json(version.ToJsonString()))).EnsureSuccessStatusCode();
		var session = Some.Id;
		await Play(running, session, Some.First(session));

		var (against, without) = ((await Counted(running, "0.3"))[0], (await Counted(running, null))[0]);

		against.GetProperty("lacks").EnumerateArray().Select(static thing => thing.GetString()).ShouldBe(["foe/heron", "letter/for-the-rain"], ignoreOrder: true);
		against.GetProperty("otherwise").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["fight"]);
		without.GetProperty("lacks").GetArrayLength().ShouldBe(0);
	}

	[Test]
	public async Task What_is_big_is_packed_for_whoever_can_unpack_it()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		var session = Some.Id;
		await Play(running, session, Some.First(session));
		using var reader = running.Caller("read");
		foreach (var path in (string[])["sessions/counted", $"files/{Example.HashOf(Example.Files[1])}", "versions/0.2"])
		{
			using var ask = new HttpRequestMessage(HttpMethod.Get, path) { Headers = { { "Accept-Encoding", "br" } } };
			using var answer = await reader.SendAsync(ask);
			answer.EnsureSuccessStatusCode().Content.Headers.ContentEncoding.ShouldBe(["br"], path);
		}
	}

	private static async Task Play(Running running, string session, string first, params string[] lines)
	{
		using var game = running.Caller("send");
		(await game.PostAsync($"sessions/{session}?from=0", new StringContent(first + string.Concat(lines.Select(static line => $"{line}\n"))))).EnsureSuccessStatusCode();
	}

	private static async Task<JsonElement[]> Counted(Running running, string? against)
	{
		using var reader = running.Caller("read");
		return [.. (await reader.GetStringAsync($"sessions/counted{(against is null ? "" : $"?against={against}")}")).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(static line => JsonElement.Parse(line))];
	}
}
