using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class VersionTests
{
	[Test]
	public async Task The_example_can_be_uploaded_and_everything_in_it_fits()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		using var game = running.Caller("send");
		(await game.PostAsync($"sessions/{Example.Session}?from=0", new StringContent(Example.Lines))).StatusCode.ShouldBe(HttpStatusCode.OK);

		using var reader = running.Caller("read");
		var checkedOver = await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside");
		(checkedOver.GetProperty("isKnown").GetBoolean(), checkedOver.GetProperty("aside").GetArrayLength()).ShouldBe((true, 0), checkedOver.ToString());
		JsonElement.DeepEquals(await reader.GetFromJsonAsync<JsonElement>("versions/0.2"), JsonElement.Parse(Example.Version)).ShouldBeTrue();
		(await reader.GetByteArrayAsync($"files/{Example.HashOf(Example.Files[1])}")).ShouldBe(Example.Files[1]);
	}

	[Test]
	public async Task Only_the_files_that_are_not_here_have_to_be_sent()
	{
		await using var running = await Running.Start();
		using var maker = running.Caller("version");
		string[] hashes = [.. Example.Files.Select(Example.HashOf)];
		(await Missing()).ShouldBe(hashes);

		// A version that came before its files says which, and isn't kept
		var tooSoon = await maker.PutAsync("versions/0.2", Example.Json(Example.Version));
		tooSoon.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await tooSoon.Content.ReadAsStringAsync()).ShouldContain(hashes[0]);
		(await maker.GetAsync("versions/0.2")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

		await Example.Upload(running);
		(await Missing()).ShouldBeEmpty();

		async Task<string[]?> Missing() => await (await maker.PostAsJsonAsync("files/missing", hashes)).Content.ReadFromJsonAsync<string[]>();
	}

	[Test]
	public async Task A_file_is_what_its_hash_says_or_it_is_not_taken()
	{
		await using var running = await Running.Start();
		using var maker = running.Caller("version");
		(await maker.PutAsync($"files/{Example.HashOf("one"u8.ToArray())}", new ByteArrayContent("another"u8.ToArray()))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await maker.PutAsync("files/..%2F..%2Fgame.json", new ByteArrayContent("{}"u8.ToArray()))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		Directory.EnumerateFiles(running.InGame("files")).ShouldBeEmpty();
	}

	[Test]
	public async Task A_version_is_never_another_one_later()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		using var maker = running.Caller("version");

		(await maker.PutAsync("versions/0.2", Example.Json(Example.Version))).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await maker.PutAsync("versions/0.2", Example.Json("{}"))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await maker.PutAsync("versions/0.3", Example.Json("{}"))).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await maker.DeleteAsync("versions/0.3")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await maker.GetFromJsonAsync<JsonElement[]>("versions"))!.ShouldHaveSingleItem().GetProperty("name").GetString().ShouldBe("0.2");
	}

	[Test]
	[Arguments("../keys")]
	[Arguments("Big")]
	[Arguments(".hidden")]
	public async Task A_version_is_called_nothing_that_could_be_another_file(string name)
	{
		await using var running = await Running.Start();
		using var maker = running.Caller("version");
		(await maker.PutAsync($"versions/{Uri.EscapeDataString(name)}", Example.Json("{}"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	[Arguments("""{ "evens": {} }""", "evens")]
	[Arguments("""{ "events": { "Fight": {} } }""", "needs another name")]
	[Arguments("""{ "events": { "fight": { "fields": { "time": "time" } } } }""", "means the same in every game")]
	[Arguments("""{ "events": { "reached": { "fields": { "thing": "word" } } } }""", "means the same in every game")]
	[Arguments("""{ "events": { "fight": { "fields": { "foe": { "thing": "dragon" } } } } }""", "of the kind dragon, and there is none")]
	[Arguments("""{ "events": { "fight": { "fields": { "foe": "dragon" } } } }""", "A field is")]
	[Arguments("""{ "events": { "fight": { "means": 0 } } }""", "counted from 1")]
	[Arguments("""{ "traits": { "hard": { "several": { "several": "word" } } } }""", "A field is")]
	[Arguments("""{ "reports": [{ "id": "one" }] }""", "an id and a title")]
	[Arguments("""{ "reports": [{ "id": "one", "title": "1" }, { "id": "one", "title": "2" }] }""", "more than one report called one")]
	[Arguments("""{ "maps": [{ "name": "a", "title": "A", "file": "gone" }] }""", "isn't here: gone")]
	[Arguments("""{ "kinds": { "foe": "Foe" } }""", "nothing of that kind")]
	[Arguments("""{ "leaveOut": { "slowly": true } }""", "by the trait slowly, and there is none")]
	[Arguments("""{ "events": { "fight": { "say": "Fought {foe}" } } }""", "says {foe}, and has no field called that")]
	public async Task What_is_wrong_with_a_version_is_said(string change, string expected)
	{
		await using var running = await Running.Start();
		using var maker = running.Caller("version");

		var answer = await maker.PutAsync("versions/0.9", Example.Json(change));

		answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems").EnumerateArray().Select(static problem => problem.GetString()).ShouldContain(problem => problem!.Contains(expected));
		(await maker.GetAsync("versions/0.9")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task Everything_that_is_wrong_with_the_files_is_said_at_once()
	{
		await using var running = await Running.Start();
		using var maker = running.Caller("version");
		var things = """[{ "kind": "letter", "name": "a", "title": "A", "piece": "attic" }, { "kind": "letter", "name": "a", "title": "B" }]"""u8.ToArray();
		var map = """{ "pieces": [{ "name": "pond", "x": 0, "y": 0, "width": 1, "height": 1 }, { "name": "pond", "x": 1, "y": 0, "width": 1, "height": 1 }] }"""u8.ToArray();
		foreach (var file in (byte[][])[things, map])
			(await maker.PutAsync($"files/{Example.HashOf(file)}", new ByteArrayContent(file))).EnsureSuccessStatusCode();
		var version = new JsonObject { ["things"] = Example.HashOf(things), ["maps"] = new JsonArray(new JsonObject { ["name"] = "m", ["title"] = "M", ["file"] = Example.HashOf(map) }) };

		var answer = await (await maker.PutAsJsonAsync("versions/0.9", version)).Content.ReadAsStringAsync();

		answer.ShouldSatisfyAllConditions(
			() => answer.ShouldContain("no map has a piece called that"),
			() => answer.ShouldContain("more than one thing called a"),
			() => answer.ShouldContain("more than one piece called pond"));
	}

	[Test]
	public async Task A_file_goes_with_the_last_version_that_used_it_once_it_is_old()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		await Example.Upload(running, "0.3");
		using var maker = running.Caller("version");
		await maker.DeleteAsync("versions/0.2");
		foreach (var path in Directory.EnumerateFiles(running.InGame("files")))
			File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-2));
		await running.Close();
		await running.Open();
		Directory.EnumerateFiles(running.InGame("files")).Count().ShouldBe(2);

		await maker.DeleteAsync("versions/0.3");

		Directory.EnumerateFiles(running.InGame("files")).ShouldBeEmpty();
	}

	[Test]
	[Arguments("""{ "show": "pie" }""", "one of these: table, bars, funnel, missed")]
	[Arguments("""{ "show": "funnel, missed" }""", "one of these: table, bars, funnel, missed")]
	[Arguments("""{ "show": "table", "of": "fight", "colour": "red" }""", "colour")]
	[Arguments("""{ "show": "table", "of": "dance", "by": ["piece"], "columns": [{ "title": "N", "count": "events" }] }""", "of the event dance, and the version has none")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["piece"] }""", "needs an event")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["mood"], "columns": [{ "title": "N", "count": "events" }] }""", "asks for mood, and the event fight has no field called that")]
	[Arguments("""{ "show": "table", "of": "*", "by": ["foe"], "columns": [{ "title": "N", "count": "events" }] }""", "asks for foe, and not every event has that")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "events", "where": { "mood": "bad" } }] }""", "asks for mood")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "events", "where": { "seconds": { "above": 3 } } }] }""", "has a where that isn't")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "foes" }] }""", "only events, players and sessions")]
	[Arguments("""{ "show": "table", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "events", "sum": "seconds" }] }""", "has to be one of")]
	[Arguments("""{ "show": "bars", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "events" }], "sort": "M" }""", "no column with the title M")]
	[Arguments("""{ "show": "bars", "of": "fight", "by": ["foe"], "columns": [{ "title": "N", "count": "events" }], "notice": { "say": "{M} in {row}", "by": "N" } }""", "says {M}")]
	[Arguments("""{ "show": "funnel" }""", "has no steps")]
	[Arguments("""{ "show": "funnel", "steps": [{ "title": "Any dragon", "any": { "kind": "dragon" } }] }""", "has the step Any dragon, and there is nothing that is like that")]
	[Arguments("""{ "show": "funnel", "steps": [{ "title": "Both", "any": { "kind": "foe" }, "each": { "kind": "foe" } }] }""", "has a step that isn't")]
	public async Task A_report_that_could_only_ever_be_empty_is_wrong(string report, string expected)
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		using var maker = running.Caller("version");
		var version = JsonNode.Parse(Example.Version)!;
		var asked = JsonNode.Parse(report)!;
		(asked["id"], asked["title"]) = ("one", "One");
		version["reports"] = new JsonArray(asked);

		var answer = await maker.PutAsJsonAsync("versions/0.9", version);

		answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems").EnumerateArray().Select(static problem => problem.GetString()).ShouldContain(problem => problem!.Contains(expected));
	}
}
