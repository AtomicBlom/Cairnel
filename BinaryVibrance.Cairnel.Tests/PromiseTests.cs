using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>
/// What games that players already have send, letter for letter, and what they make of the answers. Nobody can change those any more, so if one of these
/// fails it is the server that is wrong. Whatever has to be different gets an address of its own beside these, and tests of its own beside these.
/// </summary>
public sealed class PromiseTests
{
	private const string Session = "0b6d1f0c9a5e4f7e8d3c2b1a09f8e7d6";
	private const string Copy = "c4a1f2e3d4b5968778695a4b3c2d1e0f";
	private const string Begun = $$$"""{"session":"{{{Session}}}","copy":"{{{Copy}}}","version":"0.2","traits":{"slowly":false,"played-with":"touch"}}""" + "\n";
	private const string More = """{"event":"at","time":4.5,"piece":"wall","x":3.5,"y":1}""" + "\n";

	[Test]
	public async Task A_session_is_sent_in_pieces_and_goes_on_from_the_number_in_the_answer()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");

		(await Post(game, $"sessions/{Session}?from=0", Begun)).ShouldBe((HttpStatusCode.OK, $"{Begun.Length}"));
		// An earlier run of it may have got further than it knows
		(await Post(game, $"sessions/{Session}?from=0", More)).ShouldBe((HttpStatusCode.Conflict, $"{Begun.Length}"));
		(await Post(game, $"sessions/{Session}?from={Begun.Length}", More)).ShouldBe((HttpStatusCode.OK, $"{Begun.Length + More.Length}"));
		// What is never going to be taken has one of these two, and is sent no more
		(await Post(game, "sessions/none?from=0", Begun)).Status.ShouldBe(HttpStatusCode.BadRequest);
		(await Post(game, $"sessions/{Session}?from={Begun.Length + More.Length}", new string('x', 300_000) + "\n")).Status.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
	}

	[Test]
	public async Task A_recording_waits_for_its_session_and_is_answered_with_its_hash()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		byte[] what = [1, 2, 3, 4];
		var hash = Convert.ToHexStringLower(SHA256.HashData(what));

		(await game.PutAsync($"sessions/{Session}/recordings/{hash}", new ByteArrayContent(what))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Post(game, $"sessions/{Session}?from=0", Begun);

		using var there = await game.PutAsync($"sessions/{Session}/recordings/{hash}", new ByteArrayContent(what));
		(there.StatusCode, (await there.Content.ReadAsStringAsync()).Trim()).ShouldBe((HttpStatusCode.OK, hash));
	}

	[Test]
	public async Task A_bug_report_is_answered_with_its_number_and_has_the_same_if_it_is_sent_again()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		const string Bug = "5d0e8f3a2b1c4d5e6f708192a3b4c5d6";
		const string Form = $$$"""

			--cairnel-{{{Bug}}}
			Content-Disposition: form-data; name="bug"
			Content-Type: application/json

			{"id":"{{{Bug}}}","version":"0.2","made":"2027-01-01T12:00:00+00:00","text":"The heron is stuck","session":"{{{Session}}}","time":4.5,"piece":"wall","x":3.5,"y":1,"isCrash":true,"marks":[{"shape":"box","x":120,"y":80,"toX":420,"toY":200,"text":"He stands in the wall"}],"about":{"Where":"The Pond"}}
			--cairnel-{{{Bug}}}
			Content-Disposition: form-data; name="file"; filename="log.txt"
			Content-Type: application/octet-stream

			It went wrong
			--cairnel-{{{Bug}}}--

			""";

		foreach (var status in (HttpStatusCode[])[HttpStatusCode.Created, HttpStatusCode.OK])
		{
			using var form = new StringContent(Form.ReplaceLineEndings("\r\n")) { Headers = { ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary=cairnel-{Bug}") } };
			using var answer = await game.PostAsync("bugs", form);
			(answer.StatusCode, await answer.Content.ReadAsStringAsync()).ShouldBe((status, "1001"));
		}

		using var reader = running.Caller("read");
		var bug = (await reader.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("bug");
		(bug.GetProperty("text").GetString(), bug.GetProperty("isCrash").GetBoolean(), bug.GetProperty("session").GetString(), bug.GetProperty("piece").GetString(), bug.GetProperty("marks").GetArrayLength(), bug.GetProperty("about").GetProperty("Where").GetString())
			.ShouldBe(("The heron is stuck", true, Session, "wall", 1, "The Pond"));
		(await reader.GetStringAsync("bugs/1001/files/1")).ShouldBe("It went wrong");
	}

	[Test]
	public async Task All_that_a_copy_of_the_game_sent_can_be_deleted_by_it()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		await Post(game, $"sessions/{Session}?from=0", Begun);

		(await Post(game, "sessions/forget", Copy)).Status.ShouldBe(HttpStatusCode.NoContent);

		using var reader = running.Caller("read");
		(await reader.GetFromJsonAsync<JsonElement[]>("sessions"))!.ShouldBeEmpty();
	}

	private static async Task<(HttpStatusCode Status, string Text)> Post(HttpClient game, string path, string text)
	{
		using var answer = await game.PostAsync(path, new ByteArrayContent(Encoding.UTF8.GetBytes(text)));
		return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
	}
}
