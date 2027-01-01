using System.Net;
using System.Net.Http.Json;
using System.Text;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Sessions;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class SessionTests
{
	[Test]
	public async Task A_session_comes_a_few_lines_at_a_time()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var session = Some.Id;
		var first = Some.First(session);

		(await Send(game, session, 0, first)).StatusCode.ShouldBe(HttpStatusCode.OK);
		// Sent again, as the answer never got there
		var again = await Send(game, session, 0, first);
		(again.StatusCode, await again.Content.ReadAsStringAsync()).ShouldBe((HttpStatusCode.Conflict, $"{first.Length}"));
		(await Send(game, session, first.Length, "{}\n")).StatusCode.ShouldBe(HttpStatusCode.OK);

		using var reader = running.Caller("read");
		var kept = (await running.Sessions()).ShouldHaveSingleItem();
		// Who played it is there in the place of what their copy of the game goes by
		(await reader.GetStringAsync("sessions/1")).ShouldBe($"{{\"player\":\"{kept.Player}\",\"session\":\"{session}\",\"version\":\"0.2\"}}\n{{}}\n");
		(kept.Number, kept.Session, kept.Version, kept.Length).ShouldBe((1, session, "0.2", first.Length + 3));
	}

	[Test]
	public async Task The_server_takes_nothing_that_no_game_would_send()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var session = Some.Id;
		string[] unsound =
		[
			"", "not json\n", "[1]\n", $"{{\"session\":\"{session}\"}}\n", Some.First(session).TrimEnd(), Some.First(Some.Id), Some.First(session, "../../etc"), Some.First(session, version: "../keys"),
			Some.First(session) + "{}\n\n", Some.First(session) + $"{{\"what\":\"{new string('a', 20_000)}\"}}\n",
		];
		foreach (var lines in unsound)
			(await Send(game, session, 0, lines)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, lines[..Math.Min(80, lines.Length)]);
		(await Send(game, "..%2F..%2Fgroups", 0, Some.First(session))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await Send(game, session, 0, Some.First(session) + string.Concat(Enumerable.Repeat("{\"a\":1}\n", 40_000)))).StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);

		Directory.EnumerateFiles(running.InGame("sessions")).ShouldBeEmpty();
	}

	[Test]
	public async Task A_session_goes_on_from_its_last_whole_line_after_the_server_was_cut_off()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var session = Some.Id;
		var first = Some.First(session);
		await Send(game, session, 0, first);
		await running.Close();
		File.AppendAllText(running.InGame("sessions", "1.jsonl"), "{\"what\":\"ha");
		await running.Open();

		(await Send(game, session, first.Length, "{}\n")).StatusCode.ShouldBe(HttpStatusCode.OK);

		using var reader = running.Caller("read");
		(await reader.GetStringAsync("sessions/1")).ShouldEndWith("}\n{}\n");
	}

	[Test]
	public async Task All_that_a_copy_of_the_game_sent_can_be_deleted_recordings_and_all()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var (mine, others, copy) = (Some.Id, Some.Id, Some.Id);
		await Send(game, mine, 0, Some.First(mine, copy));
		await Send(game, others, 0, Some.First(others));
		foreach (var session in (string[])[mine, others])
			(await Record(game, session, "a replay"u8.ToArray())).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await game.PostAsync("sessions/forget", new StringContent(copy))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		using var reader = running.Caller("read");
		(await running.Sessions()).ShouldHaveSingleItem().Session.ShouldBe(others);
		Directory.EnumerateFiles(running.InGame("recordings")).ShouldHaveSingleItem();
		(await reader.GetByteArrayAsync($"sessions/2/recordings/{Example.HashOf("a replay"u8.ToArray())}")).ShouldBe("a replay"u8.ToArray());
	}

	[Test]
	public async Task A_recording_is_what_its_hash_says_and_belongs_to_a_session()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var session = Some.Id;
		(await Record(game, session, [1, 2, 3])).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		await Send(game, session, 0, Some.First(session));

		(await game.PutAsync($"sessions/{session}/recordings/{new string('a', 64)}", new ByteArrayContent([1, 2, 3]))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await Record(game, session, [1, 2, 3])).StatusCode.ShouldBe(HttpStatusCode.OK);

		Directory.EnumerateFiles(running.InGame("recordings")).ShouldHaveSingleItem();
	}

	[Test]
	public async Task There_is_a_limit_to_all_of_it_and_no_number_is_given_twice()
	{
		await using var running = await Running.Start();
		var (one, two) = (Some.Id, Some.Id);
		var store = Store(150);
		store.Add(one, 0, Encoding.UTF8.GetBytes(Some.First(one)), new Sender(1, IsTrusted: true)).Taken.ShouldBe(Taken.Kept);
		store.Add(two, 0, Encoding.UTF8.GetBytes(Some.First(two)), new Sender(1, IsTrusted: true)).Taken.ShouldBe(Taken.Full);
		store.Delete(1).ShouldBeTrue();
		Store(150).Add(two, 0, Encoding.UTF8.GetBytes(Some.First(two)), new Sender(1, IsTrusted: true)).Taken.ShouldBe(Taken.Kept);
		Store(150).All().ShouldHaveSingleItem().Number.ShouldBe(2);

		SessionStore Store(long most) => new(running.Inside("full"), () => most, new RecordingStore(running.Inside("full-recordings"), () => most));
	}

	private static Task<HttpResponseMessage> Send(HttpClient game, string session, long from, string lines) => game.PostAsync($"sessions/{session}?from={from}", new StringContent(lines));

	private static Task<HttpResponseMessage> Record(HttpClient game, string session, byte[] what) => game.PutAsync($"sessions/{session}/recordings/{Example.HashOf(what)}", new ByteArrayContent(what));
}
