using System.Net;
using System.Net.Http.Json;
using BinaryVibrance.Cairnel.Server.Openers;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Which program opens which suggestions.</summary>
public sealed class OpenerTests
{
	private static readonly Opener Maker = new("map", "Map Maker", "map-maker://cairnel/{report}/{suggestion}");

	[Test]
	public async Task What_opens_a_suggestion_is_kept_and_told_to_everybody_who_looks()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<Opener[]>("openers")).ShouldBeEmpty();
		Opener site = new("text/english", "Words", "https://words.example/{report}?which={suggestion}");

		(await owner.PutAsJsonAsync("games/snail/openers", (Opener[])[Maker, site])).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();
		using var later = running.Caller("read");
		(await later.GetFromJsonAsync<Opener[]>("openers")).ShouldBe([Maker, site]);

		using var again = running.Caller("owner");
		(await again.PutAsJsonAsync("games/snail/openers", (Opener[])[site])).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await later.GetFromJsonAsync<Opener[]>("openers")).ShouldBe([site]);
	}

	[Test]
	[Arguments("javascript:alert({report})")]
	[Arguments("JavaScript:alert({report})")]
	[Arguments(" javascript:alert({report})")]
	[Arguments("java\nscript:alert({report})")]
	[Arguments("data:text/html,{report}")]
	[Arguments("file:///C:/{report}")]
	[Arguments("http://words.example/{report}")]
	[Arguments("//words.example/{report}")]
	[Arguments("/games/{report}")]
	[Arguments("map-maker:// {report}")]
	[Arguments("map-maker://cairnel")]
	[Arguments("map-maker://cairnel/{report}/{key}")]
	[Arguments("https://{report}:x/")]
	[Arguments("")]
	public async Task Nobody_is_given_a_link_that_does_something_else_than_open_a_program(string link)
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PutAsJsonAsync("games/snail/openers", (Opener[])[Maker])).StatusCode.ShouldBe(HttpStatusCode.OK);

		var answer = await owner.PutAsJsonAsync("games/snail/openers", (Opener[])[Maker with { Kind = "text", Link = link }]);
		answer.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await answer.Content.ReadAsStringAsync()).ShouldContain("link");

		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<Opener[]>("openers")).ShouldBe([Maker]);
	}

	[Test]
	[Arguments("""[null]""")]
	[Arguments("""[{ "title": "Map Maker", "link": "map-maker://{report}" }]""")]
	[Arguments("""[{ "kind": "map", "link": "map-maker://{report}" }]""")]
	[Arguments("""[{ "kind": "map", "title": "Map Maker" }]""")]
	[Arguments("""[{ "kind": "map", "title": "One", "link": "one://{report}" }, { "kind": "map", "title": "Two", "link": "two://{report}" }]""")]
	public async Task Half_of_one_or_two_for_the_same_kind_are_turned_down(string openers)
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PutAsync("games/snail/openers", new StringContent(openers, mediaType: new("application/json")))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}
}
