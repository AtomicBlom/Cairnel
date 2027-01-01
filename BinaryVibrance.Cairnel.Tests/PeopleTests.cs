using System.Net;
using System.Net.Http.Json;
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
		foreach (var (path, type) in ((string, string)[])[("/", "text/html"), ("/page.css", "text/css"), ("/page.js", "text/javascript")])
		{
			using var answer = await browser.GetAsync(path);
			answer.Content.Headers.ContentType!.MediaType.ShouldBe(type);
			var policy = answer.Headers.GetValues("Content-Security-Policy").ShouldHaveSingleItem();
			policy.ShouldStartWith("default-src 'none'; script-src 'self'; style-src 'self';");
			policy.ShouldContain("frame-ancestors 'none'");
		}
	}

	private static Task<JsonElement> Me(HttpClient browser) => browser.GetFromJsonAsync<JsonElement>("me");

	private static async Task<string[]> GamesOf(HttpClient browser) =>
		[.. (await browser.GetFromJsonAsync<JsonElement[]>("games"))!.Select(static game => $"{game.GetProperty("name")} {(game.TryGetProperty("role", out var role) ? role.GetString() : "")}")];
}
