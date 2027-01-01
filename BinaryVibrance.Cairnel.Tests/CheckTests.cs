using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What is counted of a session, and what is set aside.</summary>
public sealed class CheckTests
{
	[Test]
	[Arguments("""{"event":"fight","time":1,"foe":"heron","outcome":"won","seconds":3,"carrying":[]}""", null)]
	[Arguments("""{"event":"fight","time":1}""", null)]
	[Arguments("""{"event":"at","time":1,"piece":"pond","x":1,"y":2,"z":3,"player":2}""", null)]
	[Arguments("""{"event":"began","time":1,"run":"77aa88bb99cc00dd11ee22ff33445566"}""", null)]
	[Arguments("""{"time":1}""", "which event")]
	[Arguments("""{"event":"fight"}""", "when it was")]
	[Arguments("""{"event":"dance","time":1}""", "no event called dance")]
	[Arguments("""{"event":"fight","time":-1}""", "a time in seconds")]
	[Arguments("""{"event":"fight","time":1,"mood":"bad"}""", "no field called mood")]
	[Arguments("""{"event":"fight","time":1,"foe":"for-the-toad"}""", "a foe that the version has")]
	[Arguments("""{"event":"fight","time":1,"outcome":"draw"}""", "one of won, lost, left")]
	[Arguments("""{"event":"fight","time":1,"carrying":["heron"]}""", "a letter that the version has")]
	[Arguments("""{"event":"fight","time":1,"carrying":"for-the-toad"}""", "a list")]
	[Arguments("""{"event":"at","time":1,"piece":"attic"}""", "no map has a piece called attic")]
	[Arguments("""{"event":"at","time":1,"player":0}""", "counted from 1")]
	[Arguments("""{"event":"reached","time":1,"thing":"heron"}""", "doesn't say kind")]
	[Arguments("""{"event":"reached","time":1,"kind":7,"thing":"heron"}""", "kind")]
	[Arguments("""{"event":"reached","time":1,"kind":"foe","thing":"toad"}""", "a foe that the version has")]
	[Arguments("""{"event":"began","time":1,"run":"first"}""", "32 letters")]
	[Arguments("""{"event":"began","time":1,"run":"77aa88bb99cc00dd11ee22ff33445566","map":"attic"}""", "no map called attic")]
	[Arguments("""{"event":"began","time":1,"run":"77aa88bb99cc00dd11ee22ff33445566","map":{"seed":1}}""", "made from")]
	[Arguments("""{"event":"traits","time":1,"traits":{"slowly":"very"}}""", "true or false")]
	[Arguments("""{"event":"traits","time":1,"traits":{"hungry":true}}""", "no trait called hungry")]
	public async Task A_line_fits_its_version_or_is_set_aside_with_a_reason(string line, string? why)
	{
		await using var running = await Running.Start();
		await Example.Upload(running);

		var aside = await Aside(running, line);

		if (why is null)
			aside.ShouldBeEmpty();
		else
		{
			var only = aside.ShouldHaveSingleItem();
			only.GetProperty("line").GetInt32().ShouldBe(2);
			only.GetProperty("why").GetString().ShouldNotBeNull().ShouldContain(why, Case.Insensitive);
		}
	}

	[Test]
	public async Task The_pieces_of_a_map_that_was_made_up_are_not_held_against_the_version()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);

		var aside = await Aside(running,
			"""{"event":"began","time":1,"run":"77aa88bb99cc00dd11ee22ff33445566","map":{"from":{"seed":4711},"generator":2,"fingerprint":"ab12"}}""",
			"""{"event":"at","time":2,"piece":"deck-3","x":1,"y":1}""",
			"""{"event":"began","time":3,"run":"00aa88bb99cc00dd11ee22ff33445566","map":"garden"}""",
			"""{"event":"at","time":4,"piece":"deck-3","x":1,"y":1}""");

		aside.ShouldHaveSingleItem().GetProperty("line").GetInt32().ShouldBe(5);
	}

	[Test]
	public async Task A_session_that_came_before_its_version_is_kept_and_counted_once_that_is_here()
	{
		await using var running = await Running.Start();
		using var reader = running.Caller("read");
		(await Aside(running, """{"event":"dance","time":1}""")).ShouldBeEmpty();
		(await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside")).GetProperty("isKnown").GetBoolean().ShouldBeFalse();

		await Example.Upload(running);

		var after = await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside");
		(after.GetProperty("isKnown").GetBoolean(), after.GetProperty("aside").GetArrayLength()).ShouldBe((true, 1));
	}

	private static async Task<JsonElement[]> Aside(Running running, params string[] lines)
	{
		using var game = running.Caller("send");
		var session = Some.Id;
		(await game.PostAsync($"sessions/{session}?from=0", new StringContent(Some.First(session) + string.Concat(lines.Select(static line => $"{line}\n"))))).EnsureSuccessStatusCode();
		using var reader = running.Caller("read");
		return [.. (await reader.GetFromJsonAsync<JsonElement>("sessions/1/aside")).GetProperty("aside").EnumerateArray()];
	}
}
