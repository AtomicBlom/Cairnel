using System.Net;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What somebody can do who took the key out of a game, or who has lost the one that they had.</summary>
public sealed class StrangerTests
{
	[Test]
	public async Task What_strangers_say_takes_up_room_and_leaves_some_for_whoever_makes_the_game()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var ours = running.Caller("trusted");
		await owner.PutAsJsonAsync("games/snail", new { title = "snail", room = new { bugs = 1 } });
		var sent = 0;
		// Each from somewhere else, as one address can only send so often
		while (sent < 200 && await From($"198.51.100.{sent}") == HttpStatusCode.Created)
			sent++;

		sent.ShouldBeInRange(50, 80);
		(await ours.PostAsync("bugs", Long())).StatusCode.ShouldBe(HttpStatusCode.Created);

		async Task<HttpStatusCode> From(string address)
		{
			using var stranger = At(running, address);
			return (await stranger.PostAsync("bugs", Long())).StatusCode;
		}

		static HttpContent Long() => Some.Bug(text: new string('a', 10_000));
	}

	[Test]
	public async Task There_are_only_so_many_reports_that_nobody_vouches_for()
	{
		await using var running = await Running.Start();
		var folder = running.Inside("many");
		for (var number = 1001; number < 1001 + BugStore.MostOfStrangers; number++)
			await File.WriteAllTextAsync(Path.Combine(Directory.CreateDirectory(Path.Combine(folder, $"{number}")).FullName, "bug.json"),
				JsonSerializer.Serialize(new { number, came = "2027-01-01T12:00:00Z", bug = new { id = Some.Id, version = "0.2", made = "2027-01-01T12:00:00Z" }, files = Array.Empty<object>() }));
		var store = new BugStore(folder, static () => 1 << 30);

		store.Prepare(100, isFromStranger: true).ShouldBeNull();
		using (var ours = store.Prepare(100, isFromStranger: false))
			ours.ShouldNotBeNull();
		store.Confirm(1001, "anna");
		using var one = store.Prepare(100, isFromStranger: true);
		one.ShouldNotBeNull();
	}

	[Test]
	public async Task Room_for_what_is_on_its_way_is_not_given_out_twice()
	{
		await using var running = await Running.Start();
		var store = new BugStore(running.Inside("some"), static () => 1000);
		using (store.Prepare(800, isFromStranger: false).ShouldNotBeNull())
			store.Prepare(800, isFromStranger: false).ShouldBeNull();
		using var again = store.Prepare(800, isFromStranger: false);
		again.ShouldNotBeNull();
	}

	[Test]
	public async Task Half_a_letter_is_taken_from_nobody_and_one_from_before_costs_nobody_the_rest()
	{
		await using var running = await Running.Start();
		await Example.Upload(running);
		using var stranger = running.Caller("send");
		using var reader = running.Caller("read");
		var (session, other) = (Some.Id, Some.Id);
		(await stranger.PostAsync($"sessions/{session}?from=0", new StringContent(Some.First(session)))).EnsureSuccessStatusCode();
		foreach (var line in (string[])["{\"event\":\"\\ud800\",\"time\":1}\n", "{\"\\ud800\":1}\n", "{\"a\":[{\"b\":\"\\udc00\"}]}\n"])
			(await stranger.PostAsync($"sessions/{session}?from={Some.First(session).Length}", new StringContent(line))).StatusCode.ShouldBe(HttpStatusCode.BadRequest, line);
		(await stranger.PostAsync("bugs", Some.Form($"{{\"id\":\"{Some.Id}\",\"version\":\"0.2\",\"made\":\"2027-01-01T12:00:00Z\",\"text\":\"\\ud800\"}}"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

		await running.Close();
		File.AppendAllText(running.InGame("sessions", "1.jsonl"), "{\"event\":\"\\ud800\",\"time\":1}\n");
		await running.Open();
		(await stranger.PostAsync($"sessions/{other}?from=0", new StringContent(Some.First(other)))).EnsureSuccessStatusCode();

		var counted = (await reader.GetStringAsync("sessions/counted")).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(static line => JsonElement.Parse(line)).Where(static line => line.TryGetProperty("session", out _));
		counted.Select(static said => said.GetProperty("aside").GetInt32()).ShouldBe([1, 0]);
		(await reader.GetAsync("sessions/1/aside")).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	public async Task Somebody_who_goes_quiet_takes_up_nobody_else_s_place()
	{
		await using var running = await Running.Start();
		using var stranger = At(running, "203.0.113.7");
		using var player = At(running, "203.0.113.8");
		using var ours = running.Caller("trusted");
		var silent = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SlowRequest.Begin(running, "POST", "/games/snail/bugs", $"Authorization: Bearer {running.Key("send")}\r\nX-Forwarded-For: 203.0.113.7", Some.Bug())));
		await Waiting.Awhile();

		(await stranger.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
		var session = Some.Id;
		(await stranger.PostAsync($"sessions/{session}?from=0", new StringContent(Some.First(session)))).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
		(await player.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);
		(await ours.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);

		foreach (var one in silent)
			one.Dispose();
		await Waiting.Awhile();
		(await stranger.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task The_server_hangs_up_on_somebody_who_stays_quiet()
	{
		await using var running = await Running.Start();
		await running.Close();
		await running.Open(patience: TimeSpan.FromSeconds(1));
		// The first request waits for the server to work out its routes, which takes long beside all the other tests, and nobody is hung up on meanwhile
		using (var reader = running.Caller("read"))
			await reader.GetStringAsync("bugs");
		using var silent = await SlowRequest.Begin(running, "POST", "/games/snail/bugs", $"Authorization: Bearer {running.Key("send")}", Some.Bug());

		(await silent.Answer().WaitAsync(TimeSpan.FromSeconds(20))).ShouldBeEmpty();

		await Waiting.Until(() => !Directory.EnumerateDirectories(running.InGame("bugs")).Any());
	}

	[Test]
	public async Task Whoever_reads_what_was_played_can_neither_add_to_what_is_ours_nor_delete_it()
	{
		await using var running = await Running.Start();
		using var stranger = running.Caller("send");
		using var ours = running.Caller("trusted");
		using var reader = running.Caller("read");
		var (session, copy) = (Some.Id, Some.Id);
		var first = Some.First(session, copy);
		(await ours.PostAsync($"sessions/{session}?from=0", new StringContent(first))).EnsureSuccessStatusCode();

		foreach (var path in (string[])["sessions", "sessions/1", "sessions/counted"])
			(await reader.GetStringAsync(path)).ShouldNotContain(copy, Case.Insensitive, path);
		(await stranger.PostAsync($"sessions/{session}?from={first.Length}", new StringContent("{}\n"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await stranger.PutAsync($"sessions/{session}/recordings/{Example.HashOf([1])}", new ByteArrayContent([1]))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		await stranger.PostAsync("sessions/forget", new StringContent(copy));
		(await running.Sessions()).ShouldHaveSingleItem().Length.ShouldBe(first.Length);

		(await ours.PostAsync($"sessions/{session}?from={first.Length}", new StringContent("{}\n"))).StatusCode.ShouldBe(HttpStatusCode.OK);
		await ours.PostAsync("sessions/forget", new StringContent(copy));
		(await running.Sessions()).ShouldBeEmpty();
	}

	[Test]
	public async Task The_keys_of_somebody_who_no_longer_has_the_server_stop_working_where_they_run_nothing()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Register("moth");
		await running.Invite("anna", isOwner: true);
		await running.Join("moth", "anna", "run");
		using var anna = await running.SignedIn("anna");
		var id = (await owner.GetFromJsonAsync<JsonElement[]>("people"))!.Single().GetProperty("id").GetInt64();
		var keys = new Dictionary<string, string>();
		foreach (var game in (string[])["snail", "moth"])
			keys[game] = (await (await anna.PostAsJsonAsync($"games/{game}/keys", new { kind = "work" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;
		(await owner.GetFromJsonAsync<JsonElement[]>("games/snail/keys"))!.Last().GetProperty("by").GetString().ShouldBe("anna");

		(await owner.PutAsJsonAsync($"people/{id}", new { isOwner = false })).EnsureSuccessStatusCode();

		using var snail = running.WithKey(keys["snail"]);
		(await snail.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		using var moth = running.WithKey(keys["moth"], "games/moth/");
		(await moth.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	public async Task A_key_that_is_deleted_while_something_comes_in_has_it_kept_no_more()
	{
		await using var running = await Running.Start();
		using var stranger = running.Caller("send");
		using var ours = running.Caller("trusted");
		using var owner = running.Caller("owner");
		var (there, other, copy) = (Some.Id, Some.Id, Some.Id);
		(await stranger.PostAsync($"sessions/{there}?from=0", new StringContent(Some.First(there, copy)))).EnsureSuccessStatusCode();
		(await ours.PostAsync("bugs", Some.Bug())).EnsureSuccessStatusCode();
		var recording = "a replay"u8.ToArray();
		(string Kind, string Method, string Path, HttpContent What)[] all =
		[
			("send", "POST", "bugs", Some.Bug()),
			("trusted", "POST", "bugs", Some.Bug()),
			("send", "POST", $"sessions/{other}?from=0", new StringContent(Some.First(other))),
			("send", "POST", "sessions/forget", new StringContent(copy)),
			("send", "PUT", $"sessions/{there}/recordings/{Example.HashOf(recording)}", new ByteArrayContent(recording)),
			("version", "PUT", $"files/{Example.HashOf(recording)}", new ByteArrayContent(recording)),
			("version", "PUT", "versions/0.2", Example.Json("{\"events\":{}}")),
			("work", "PUT", "groups/heron?was=0", new StringContent("State: ready")),
			("work", "POST", "bugs/1001/evidence", new MultipartFormDataContent { { Example.Json("{\"outcome\":\"seen\",\"text\":\"It is so\"}"), "finding" } }),
			("work", "PATCH", "bugs/1001/sorting", Example.Json("{\"tags\":[\"heron\"]}")),
		];
		var keys = new List<(int Id, string Key)>();
		foreach (var (kind, _, _, _) in all)
			keys.Add(await running.MakeKey("snail", kind));
		// None waits for another, as the server gives up on one that takes too long
		await Task.WhenAll(all.Zip(keys, async (one, key) =>
		{
			using var request = await SlowRequest.Begin(running, one.Method, $"/games/snail/{one.Path}", $"Authorization: Bearer {key.Key}\r\nX-Forwarded-For: 203.0.113.{key.Id}", one.What);
			// Until the server has looked at the key, which is before it waits for the rest
			await Waiting.Awhile();
			(await owner.DeleteAsync($"games/snail/keys/{key.Id}")).EnsureSuccessStatusCode();
			(await request.Finish()).ShouldStartWith("HTTP/1.1 401", customMessage: $"{one.Method} {one.Path} with {one.Kind}");
		}));

		using var reader = running.Caller("read");
		var bug = (await reader.GetFromJsonAsync<JsonElement[]>("bugs"))!.ShouldHaveSingleItem();
		(bug.TryGetProperty("evidence", out _), bug.TryGetProperty("sorting", out _)).ShouldBe((false, false));
		(await reader.GetFromJsonAsync<JsonElement[]>("groups"))!.ShouldBeEmpty();
		(await reader.GetFromJsonAsync<JsonElement[]>("versions"))!.ShouldBeEmpty();
		(await running.Sessions()).ShouldHaveSingleItem().Session.ShouldBe(there);
		foreach (var folder in (string[])["recordings", "files"])
			Directory.EnumerateFiles(running.InGame(folder)).ShouldBeEmpty(folder);
	}

	/// <summary>A player somewhere else, as the proxy says.</summary>
	private static HttpClient At(Running running, string address)
	{
		var player = running.Caller("send");
		player.DefaultRequestHeaders.Add("X-Forwarded-For", address);
		return player;
	}
}
