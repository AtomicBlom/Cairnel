using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class PeopleTests
{
	[Test]
	public async Task Somebody_who_was_invited_signs_in_and_stays_signed_in()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		using var anna = await running.SignedIn("anna");

		(await Me(anna)).GetProperty("name").GetString().ShouldBe("anna");
		(await Me(anna)).GetProperty("isOwner").GetBoolean().ShouldBeTrue();
		running.GitHub.Scope.ShouldBeNullOrEmpty();
		await running.Close();
		await running.Open();
		(await Me(anna)).GetProperty("name").GetString().ShouldBe("anna");
	}

	[Test]
	public async Task Nobody_comes_in_who_was_not_invited()
	{
		await using var running = await Running.WithGitHub();
		using var browser = running.Browser();
		running.GitHub.Who = "Bert";

		(await browser.SignIn()).ShouldBe("/?uninvited");

		(await Me(browser)).TryGetProperty("name", out _).ShouldBeFalse();
		(await browser.GetAsync("games")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
	}

	[Test]
	public async Task A_person_is_their_number_and_not_their_name()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", addsGames: true);
		(running.GitHub.People["cleo"], running.GitHub.People["anna"]) = (running.GitHub.People["anna"], running.GitHub.People["cleo"]);

		running.GitHub.Who = "anna";
		using var another = running.Browser();
		(await another.SignIn()).ShouldBe("/?uninvited");
		using var anna = await running.SignedIn("cleo");

		(await Me(anna)).GetProperty("addsGames").GetBoolean().ShouldBeTrue();
		using var owner = running.Caller("owner");
		(await owner.GetFromJsonAsync<JsonElement[]>("people"))!.ShouldHaveSingleItem().GetProperty("name").GetString().ShouldBe("cleo");
	}

	[Test]
	public async Task Whoever_is_removed_is_out_at_once_and_stays_so_when_invited_again()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Join("snail", "Bert", "look");
		using var bert = await running.SignedIn("Bert");
		(await bert.GetAsync("games/snail/bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await owner.DeleteAsync("people/12")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await bert.GetAsync("games/snail/bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

		await running.Invite("Bert");
		(await Me(bert)).TryGetProperty("name", out _).ShouldBeFalse();
		(await bert.SignIn()).ShouldBe("/");
		(await bert.GetFromJsonAsync<JsonElement[]>("games"))!.ShouldBeEmpty();
	}

	[Test]
	public async Task Signing_out_is_for_this_browser()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna");
		using var here = await running.SignedIn("anna");
		using var there = await running.SignedIn("anna");

		(await here.PostAsync("sign-out", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		(await Me(here)).TryGetProperty("name", out _).ShouldBeFalse();
		(await Me(there)).GetProperty("name").GetString().ShouldBe("anna");
	}

	[Test]
	[Arguments("cross-site")]
	[Arguments("same-site")]
	[Arguments("")]
	public async Task Another_page_can_change_nothing_as_somebody_who_is_signed_in(string from)
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		using var anna = await running.SignedIn("anna");
		using var ask = new HttpRequestMessage(HttpMethod.Put, "games/moth") { Headers = { { "Sec-Fetch-Site", from } }, Content = JsonContent.Create(new { title = "Moth" }) };

		(await anna.SendAsync(ask)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

		(await anna.PutAsJsonAsync("games/moth", new { title = "Moth" })).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task Nobody_is_signed_in_by_an_address_that_somebody_else_made()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna");
		using var anna = running.Browser();
		using var begun = await anna.GetAsync("sign-in");
		using var given = await anna.GetAsync(begun.Headers.Location);
		var back = given.Headers.Location!;
		using var another = running.Browser();

		foreach (var (browser, at) in ((Browser, string)[])[(another, $"{back}"), (another, "/sign-in/back"), (anna, $"{back}".Replace("state=", "state=x")), (anna, "/sign-in/back?error=access_denied")])
		{
			using var answer = await browser.GetAsync(at);
			answer.Headers.Location?.ToString().ShouldBe("/?failed", at);
			(await Me(browser)).TryGetProperty("name", out _).ShouldBeFalse(at);
		}
	}

	[Test]
	public async Task Behind_a_proxy_GitHub_is_told_the_address_that_everybody_uses()
	{
		await using var running = await Running.WithGitHub();
		using var browser = running.Browser();
		using var ask = new HttpRequestMessage(HttpMethod.Get, "sign-in") { Headers = { Host = "cairnel.example.com" } };
		ask.Headers.Add("X-Forwarded-Proto", "https");

		using var answer = await browser.SendAsync(ask);

		answer.Headers.Location!.Query.ShouldContain(Uri.EscapeDataString("https://cairnel.example.com/sign-in/back"));
	}

	[Test]
	public async Task A_friend_runs_their_own_game_and_has_nothing_to_do_with_the_others()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		await running.Invite("cleo", addsGames: true);
		using var anna = await running.SignedIn("anna");
		using var cleo = await running.SignedIn("cleo");

		(await cleo.PutAsJsonAsync("games/moth", new { title = "Moth" })).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await GamesOf(cleo)).ShouldBe(["moth run"]);
		// The snail is nobody's, and so it is hers who has the server
		(await GamesOf(anna)).ShouldBe(["moth ", "snail run"]);
		(await cleo.GetAsync("games/moth/bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await anna.GetAsync("games/moth/bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		(await cleo.GetAsync("games/snail/bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		(await cleo.PutAsJsonAsync("games/snail", new { title = "Mine" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
		(await cleo.PutAsJsonAsync("games/moth", new { title = "Moth", room = new { bugs = 100000 } })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await cleo.PostAsJsonAsync("people", new { name = "Bert", isOwner = true })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

		var made = await (await cleo.PostAsJsonAsync("games/moth/keys", new { kind = "read" })).Content.ReadFromJsonAsync<JsonElement>();
		using var reader = running.WithKey(made.GetProperty("key").GetString(), "games/moth/");
		(await reader.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	public async Task Nobody_fills_the_server_with_games()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("cleo", addsGames: true);
		using var cleo = await running.SignedIn("cleo");

		var answers = new List<HttpStatusCode>();
		for (var i = 0; i < 11; i++)
			answers.Add((await cleo.PutAsJsonAsync($"games/moth-{i}", new { title = "Moth" })).StatusCode);

		answers.Take(10).ShouldAllBe(static answer => answer == HttpStatusCode.Created);
		answers[10].ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task Whoever_has_the_server_still_runs_a_game_when_somebody_else_does_too()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		using var anna = await running.SignedIn("anna");

		(await anna.PostAsJsonAsync("games/snail/people", new { name = "bert", role = "run" })).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await GamesOf(anna)).ShouldBe(["snail run"]);
		(await anna.GetFromJsonAsync<JsonElement[]>("games/snail/people"))!.Select(static one => $"{one.GetProperty("name")} {one.GetProperty("role")}").ShouldBe(["anna run", "Bert run"]);
		using var bert = await running.SignedIn("Bert");
		(await bert.PutAsJsonAsync("games/snail/people/11", new { role = "look" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		(await GamesOf(anna)).ShouldBe(["snail look"]);
		(await bert.DeleteAsync("games/snail/people/11")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
		(await GamesOf(anna)).ShouldBe(["snail "]);
	}

	[Test]
	[Arguments("nobody-at-all")]
	[Arguments("a-company")]
	[Arguments("../user")]
	[Arguments("")]
	public async Task Only_a_person_on_GitHub_can_be_invited(string name)
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		(await owner.PostAsJsonAsync("people", new { name })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await owner.GetFromJsonAsync<JsonElement[]>("people"))!.ShouldBeEmpty();
	}

	[Test]
	public async Task It_says_so_when_GitHub_does_not_answer()
	{
		await using var running = await Running.WithGitHub();
		await running.GitHub.DisposeAsync();
		using var owner = running.Caller("owner");
		(await owner.PostAsJsonAsync("people", new { name = "anna" })).StatusCode.ShouldBe(HttpStatusCode.BadGateway);
	}

	[Test]
	public async Task A_server_that_GitHub_does_not_know_lets_nobody_sign_in_and_says_so()
	{
		await using var running = await Running.Start();
		using var browser = running.Browser();
		(await Me(browser)).GetProperty("canSignIn").GetBoolean().ShouldBeFalse();
		(await browser.SignIn()).ShouldBe("/");
	}

	[Test]
	public async Task The_page_runs_nothing_but_its_own()
	{
		await using var running = await Running.Start();
		using var browser = running.Browser();
		foreach (var (path, type) in ((string, string)[])[("/", "text/html"), ("/page/page.css", "text/css"), ("/page/page.js", "text/javascript"), ("/page/counting.js", "text/javascript")])
		{
			using var answer = await browser.GetAsync(path);
			answer.Content.Headers.ContentType!.MediaType.ShouldBe(type);
			var policy = answer.Headers.GetValues("Content-Security-Policy").ShouldHaveSingleItem();
			policy.ShouldStartWith("default-src 'none'; script-src 'self'; style-src 'self';");
			policy.ShouldContain("frame-ancestors 'none'");
		}
	}

	[Test]
	public async Task Somebody_who_takes_their_time_over_a_request_is_still_out_once_they_are_removed()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Join("snail", "Bert", "run");
		using var bert = await running.SignedIn("Bert");
		var body = JsonSerializer.Serialize(new { name = "Bert", role = "run" });
		using var line = new TcpClient();
		await line.ConnectAsync(running.Address.Host, running.Address.Port);
		var stream = line.GetStream();
		await stream.WriteAsync(Encoding.ASCII.GetBytes($"POST /games/snail/people HTTP/1.1\r\nHost: {running.Address.Authority}\r\nCookie: {string.Join("; ", bert.Cookies.Select(static one => $"{one.Key}={one.Value}"))}\r\nSec-Fetch-Site: same-origin\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body[..5]}"));
		// Until the server has looked at who it is, which is before it waits for the rest
		await Task.Delay(300);

		await owner.DeleteAsync("people/12");
		await stream.WriteAsync(Encoding.ASCII.GetBytes(body[5..]));

		(await new StreamReader(stream).ReadToEndAsync()).ShouldStartWith("HTTP/1.1 401");
		(await owner.GetFromJsonAsync<JsonElement[]>("people"))!.ShouldBeEmpty();
	}

	[Test]
	public async Task A_role_goes_with_the_invitation_that_it_was_given_to()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "Bert", "run");
		var was = await File.ReadAllTextAsync(running.InGame("people.json"));
		using var owner = running.Caller("owner");
		await owner.DeleteAsync("people/12");
		await running.Close();
		// As if he had been let in just as he was removed
		await File.WriteAllTextAsync(running.InGame("people.json"), was);
		await running.Open();
		await running.Invite("anna", isOwner: true);
		await running.Invite("Bert");

		using var bert = await running.SignedIn("Bert");
		(await GamesOf(bert)).ShouldBeEmpty();
		using var anna = await running.SignedIn("anna");
		(await GamesOf(anna)).ShouldBe(["snail run"]);
	}

	[Test]
	public async Task A_removal_that_could_not_be_written_down_is_not_taken_for_done()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Join("snail", "cleo", "look");
		using var cleo = await running.SignedIn("cleo");
		var inTheWay = Directory.CreateDirectory(running.Inside("people.json.new"));
		(await owner.DeleteAsync("people/13")).StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
		inTheWay.Delete();

		(await owner.DeleteAsync("people/13")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		await running.Close();
		await running.Open();
		(await cleo.GetAsync("games/snail/bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
	}

	[Test]
	[Arguments("by the owner")]
	[Arguments("from the game")]
	[Arguments("by another role")]
	public async Task The_keys_that_somebody_made_go_when_they_no_longer_run_the_game(string how)
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		var keys = new Dictionary<string, string>();
		foreach (var kind in (string[])["send", "trusted", "work"])
			keys[kind] = (await (await emil.PostAsJsonAsync("games/snail/keys", new { kind })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;

		using var gone = how switch
		{
			"by the owner" => await owner.DeleteAsync("people/15"),
			"from the game" => await owner.DeleteAsync("games/snail/people/15"),
			_ => await owner.PutAsJsonAsync("games/snail/people/15", new { role = "sort" }),
		};

		gone.EnsureSuccessStatusCode();
		using var work = running.WithKey(keys["work"]);
		(await work.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		using var trusted = running.WithKey(keys["trusted"]);
		(await trusted.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		// That one is out in the game, with people who have nothing to do with this
		using var send = running.WithKey(keys["send"]);
		(await send.PostAsync("bugs", Some.Bug())).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task Two_words_are_no_role_and_no_kind_of_key()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await running.Join("snail", "dora", "look");
		foreach (var role in (string[])["sort, run", "look, run", "3", "Run"])
			(await owner.PutAsJsonAsync("games/snail/people/14", new { role })).StatusCode.ShouldBe(HttpStatusCode.BadRequest, role);
		(await owner.PostAsJsonAsync("games/snail/keys", new { kind = "send, work" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await owner.GetFromJsonAsync<JsonElement[]>("games/snail/people"))!.ShouldHaveSingleItem().GetProperty("role").GetString().ShouldBe("look");
	}

	[Test]
	public async Task Letting_somebody_look_takes_the_game_from_nobody()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		await running.Invite("dora", isOwner: true);
		using var anna = await running.SignedIn("anna");
		using var dora = await running.SignedIn("dora");

		await anna.PostAsJsonAsync("games/snail/people", new { name = "fred", role = "look" });

		(await GamesOf(anna)).ShouldBe(["snail run"]);
		(await GamesOf(dora)).ShouldBe(["snail run"]);
	}

	[Test]
	public async Task An_open_line_ends_for_somebody_who_is_removed()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "cleo", "look");
		using var cleo = await running.SignedIn("cleo");
		using var feed = await cleo.GetAsync("games/snail/bugs/news", HttpCompletionOption.ResponseHeadersRead);
		using var news = new StreamReader(await feed.Content.ReadAsStreamAsync());
		(await news.ReadLineAsync()).ShouldBe("event: listening");
		using var owner = running.Caller("owner");
		await owner.DeleteAsync("people/13");

		using var game = running.Caller("send");
		await game.PostAsync("bugs", Some.Bug());

		(await news.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(10))).ShouldNotContain("1001");
	}

	[Test]
	public async Task Nobody_has_more_games_by_running_fewer_or_by_being_quick()
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("cleo", addsGames: true);
		await running.Invite("Bert", addsGames: true);
		using var cleo = await running.SignedIn("cleo");
		using var bert = await running.SignedIn("Bert");
		var made = 0;
		for (var i = 0; i < 12; i++)
		{
			if ((await cleo.PutAsJsonAsync($"games/moth-{i}", new { title = "Moth" })).StatusCode == HttpStatusCode.Created)
				made++;
			await cleo.PutAsJsonAsync($"games/moth-{i}/people/13", new { role = "sort" });
		}

		var atOnce = await Task.WhenAll(Enumerable.Range(0, 30).Select(async i => (await bert.PutAsJsonAsync($"games/wasp-{i}", new { title = "Wasp" })).StatusCode));

		(made, atOnce.Count(static answer => answer == HttpStatusCode.Created)).ShouldBe((10, 10));
	}

	[Test]
	public async Task Whoever_runs_a_game_has_no_more_than_its_room()
	{
		await using var running = await Running.WithGitHub();
		using var owner = running.Caller("owner");
		await owner.PutAsJsonAsync("games/snail", new { title = "Snail", room = new { files = 1 } });
		await running.Join("snail", "emil", "run");
		using var emil = await running.SignedIn("emil");
		(await emil.PutAsJsonAsync("games/snail/versions/1", new { commit = new string('y', 700 << 10) })).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await emil.PutAsJsonAsync("games/snail/versions/2", new { commit = new string('y', 700 << 10) })).StatusCode.ShouldBe(HttpStatusCode.InsufficientStorage);
		(await emil.PostAsJsonAsync("games/snail/keys", new { kind = "send", note = new string('x', 201) })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		var keys = new List<HttpStatusCode>();
		for (var i = 0; i < 100; i++)
			keys.Add((await emil.PostAsJsonAsync("games/snail/keys", new { kind = "send" })).StatusCode);
		(keys[0], keys[^1]).ShouldBe((HttpStatusCode.Created, HttpStatusCode.BadRequest));
	}

	[Test]
	public async Task Many_who_change_a_title_at_once_leave_it_whole()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");

		var answers = await Task.WhenAll(Enumerable.Range(0, 60).Select(async i => (await owner.PutAsJsonAsync("games/snail", new { title = new string((char)('a' + i % 26), 1 + i * 2000) })).StatusCode));

		answers.ShouldAllBe(static answer => answer == HttpStatusCode.OK);
		var shown = (await owner.GetFromJsonAsync<JsonElement[]>("games"))!.Single().GetProperty("title").GetString();
		JsonElement.Parse(await File.ReadAllTextAsync(running.InGame("game.json"))).GetProperty("title").GetString().ShouldBe(shown);
	}

	[Test]
	public async Task One_game_that_cannot_be_read_takes_none_of_the_others_with_it()
	{
		await using var running = await Running.Start();
		await running.Register("moth");
		await running.Close();
		await File.WriteAllTextAsync(running.InGame("game.json"), "{ \"title\": \"Sn");
		await running.Open();

		using var owner = running.Caller("owner");
		(await GamesOf(owner)).ShouldBe(["moth "]);
		// Nor is it taken for one that isn't there, and written over
		(await owner.PutAsJsonAsync("games/snail", new { title = "New" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
	}

	private static Task<JsonElement> Me(HttpClient browser) => browser.GetFromJsonAsync<JsonElement>("me");

	private static async Task<string[]> GamesOf(HttpClient browser) =>
		[.. (await browser.GetFromJsonAsync<JsonElement[]>("games"))!.Select(static game => $"{game.GetProperty("name")} {(game.TryGetProperty("role", out var role) ? role.GetString() : "")}")];
}
