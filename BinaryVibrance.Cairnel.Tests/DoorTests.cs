using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Keys;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class DoorTests
{
	// Every route that there is, and the keys and the people that it is open to. What a work key can do is there as the scope that is for that as well. The boss has the server, and the adder may have games
	private static readonly Dictionary<string, string> Opens = new()
	{
		["GET /"] = "anybody",
		["GET /page/{file}"] = "anybody",
		["GET /status"] = "anybody",
		["GET /me"] = "anybody",
		["GET /sign-in"] = "anybody",
		["GET /people"] = "owner boss",
		["POST /people"] = "owner boss",
		["PUT /people/{id:long}"] = "owner boss",
		["DELETE /people/{id:long}"] = "owner boss",
		["GET /games"] = "owner boss adder looker sorter runner guest",
		["PUT /games/{game}"] = "owner boss adder runner",
		["GET /games/{game}/people"] = "owner boss runner",
		["POST /games/{game}/people"] = "owner boss runner",
		["PUT /games/{game}/people/{id:long}"] = "owner boss runner",
		["DELETE /games/{game}/people/{id:long}"] = "owner boss runner",
		["GET /games/{game}/keys"] = "owner boss runner",
		["POST /games/{game}/keys"] = "owner boss runner",
		["DELETE /games/{game}/keys/{id:int}"] = "owner boss runner",
		["GET /games/{game}/versions"] = "version read work looker sorter runner",
		["GET /games/{game}/versions/{name}"] = "version read work looker sorter runner",
		["PUT /games/{game}/versions/{name}"] = "version runner",
		["DELETE /games/{game}/versions/{name}"] = "version runner",
		["POST /games/{game}/files/missing"] = "version runner",
		["PUT /games/{game}/files/{hash}"] = "version runner",
		["GET /games/{game}/files/{hash}"] = "version read work looker sorter runner",
		["POST /games/{game}/sessions/{session}"] = "send trusted",
		["POST /games/{game}/sessions/forget"] = "send trusted",
		["PUT /games/{game}/sessions/{session}/recordings/{hash}"] = "send trusted",
		["GET /games/{game}/sessions/counted"] = "read work looker sorter runner",
		["GET /games/{game}/sessions"] = "read work looker sorter runner",
		["GET /games/{game}/sessions/{number:int}"] = "read work looker sorter runner",
		["GET /games/{game}/sessions/{number:int}/aside"] = "read work looker sorter runner",
		["GET /games/{game}/sessions/{number:int}/recordings/{hash}"] = "read work looker sorter runner",
		["DELETE /games/{game}/sessions/{number:int}"] = "work delete sorter runner",
		["POST /games/{game}/bugs"] = "send trusted report",
		["GET /games/{game}/bugs"] = "read work looker sorter runner",
		["GET /games/{game}/bugs/news"] = "read work looker sorter runner",
		["GET /games/{game}/bugs/{number:int}"] = "read work looker sorter runner",
		["GET /games/{game}/bugs/{number:int}/files/{file:int}"] = "read work looker sorter runner",
		["DELETE /games/{game}/bugs/{number:int}"] = "work delete sorter runner",
		["PUT /games/{game}/bugs/{number:int}/confirmed"] = "owner boss runner",
		["PUT /games/{game}/bugs/{number:int}/closed"] = "work sort sorter runner",
		["POST /games/{game}/bugs/{number:int}/objections"] = "owner boss runner",
		["PATCH /games/{game}/bugs/{number:int}/sorting"] = "work sort sorter runner",
		["PUT /games/{game}/bugs/{number:int}/same-as/{other:int}"] = "work sort sorter runner",
		["DELETE /games/{game}/bugs/{number:int}/same-as"] = "work sort sorter runner",
		["POST /games/{game}/bugs/{number:int}/evidence"] = "work sort sorter runner",
		["GET /games/{game}/bugs/{number:int}/evidence/{evidence:int}/files/{file:int}"] = "read work looker sorter runner",
		["PUT /games/{game}/bugs/{topic:int}/thread/{id:guid}"] = "trusted work suggest sorter runner",
		["DELETE /games/{game}/bugs/{topic:int}/thread/{id:guid}"] = "work suggest sorter runner",
		["GET /games/{game}/bugs/{topic:int}/suggestions"] = "read work looker sorter runner",
		["GET /games/{game}/bugs/{topic:int}/suggestions/{suggestion:int}"] = "read work looker sorter runner",
		["PUT /games/{game}/bugs/{topic:int}/suggestions/{suggestion:int}/answer"] = "trusted work suggest sorter runner",
		["POST /games/{game}/bugs/{topic:int}/suggestions"] = "work suggest sorter runner",
		["PUT /games/{game}/bugs/{topic:int}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["DELETE /games/{game}/bugs/{topic:int}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["GET /games/{game}/bugs/read"] = "read work looker sorter runner",
		["PUT /games/{game}/bugs/{topic:int}/read"] = "read work looker sorter runner",
		["GET /games/{game}/groups"] = "read work looker sorter runner",
		["PUT /games/{game}/groups/{name}"] = "work group sorter runner",
		["DELETE /games/{game}/groups/{name}"] = "work group sorter runner",
		["GET /games/{game}/groups/{name}"] = "read work looker sorter runner",
		["PUT /games/{game}/groups/{name}/closed"] = "work group sorter runner",
		["PUT /games/{game}/groups/{topic}/thread/{id:guid}"] = "trusted work suggest sorter runner",
		["DELETE /games/{game}/groups/{topic}/thread/{id:guid}"] = "work suggest sorter runner",
		["GET /games/{game}/groups/{topic}/suggestions"] = "read work looker sorter runner",
		["GET /games/{game}/groups/{topic}/suggestions/{suggestion:int}"] = "read work looker sorter runner",
		["PUT /games/{game}/groups/{topic}/suggestions/{suggestion:int}/answer"] = "trusted work suggest sorter runner",
		["POST /games/{game}/groups/{topic}/suggestions"] = "work suggest sorter runner",
		["PUT /games/{game}/groups/{topic}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["DELETE /games/{game}/groups/{topic}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["GET /games/{game}/groups/read"] = "read work looker sorter runner",
		["PUT /games/{game}/groups/{topic}/read"] = "read work looker sorter runner",
		["GET /games/{game}/questions"] = "read work looker sorter runner",
		["GET /games/{game}/questions/{number:int}"] = "read work looker sorter runner",
		["POST /games/{game}/questions"] = "work suggest sorter runner",
		["PATCH /games/{game}/questions/{number:int}"] = "work suggest sorter runner",
		["PUT /games/{game}/questions/{number:int}/closed"] = "work suggest sorter runner",
		["DELETE /games/{game}/questions/{number:int}/closed"] = "work suggest sorter runner",
		["DELETE /games/{game}/questions/{number:int}"] = "work delete sorter runner",
		["PUT /games/{game}/questions/{topic:int}/thread/{id:guid}"] = "trusted work suggest sorter runner",
		["DELETE /games/{game}/questions/{topic:int}/thread/{id:guid}"] = "work suggest sorter runner",
		["GET /games/{game}/questions/{topic:int}/suggestions"] = "read work looker sorter runner",
		["GET /games/{game}/questions/{topic:int}/suggestions/{suggestion:int}"] = "read work looker sorter runner",
		["PUT /games/{game}/questions/{topic:int}/suggestions/{suggestion:int}/answer"] = "trusted work suggest sorter runner",
		["POST /games/{game}/questions/{topic:int}/suggestions"] = "work suggest sorter runner",
		["PUT /games/{game}/questions/{topic:int}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["DELETE /games/{game}/questions/{topic:int}/suggestions/{suggestion:int}"] = "work suggest sorter runner",
		["GET /games/{game}/questions/read"] = "read work looker sorter runner",
		["PUT /games/{game}/questions/{topic:int}/read"] = "read work looker sorter runner",
		["GET /games/{game}/settled"] = "read work looker sorter runner",
		["GET /games/{game}/settled/{name}"] = "read work looker sorter runner",
		["PUT /games/{game}/settled/{name}/checked"] = "work suggest sorter runner",
		["GET /games/{game}/decisions"] = "read work looker sorter runner",
		["GET /games/{game}/decisions/{number:int}"] = "read work looker sorter runner",
		["PUT /games/{game}/decisions/{number:int}/built"] = "work sort group sorter runner",
		["DELETE /games/{game}/decisions/{number:int}/built"] = "work sort group sorter runner",
		["GET /games/{game}/plans"] = "read work looker sorter runner",
		["GET /games/{game}/plans/{plan}"] = "read work looker sorter runner",
		["PUT /games/{game}/plans/{plan}"] = "work suggest sorter runner",
		["DELETE /games/{game}/plans/{plan}"] = "work delete sorter runner",
		["PUT /games/{game}/plans/{plan}/closed"] = "work suggest sorter runner",
		["DELETE /games/{game}/plans/{plan}/closed"] = "work suggest sorter runner",
		["PUT /games/{game}/plans/{plan}/parts/{part}/checked"] = "work suggest sorter runner",
		["GET /games/{game}/pieces"] = "read work looker sorter runner",
		["POST /games/{game}/pieces/taken"] = "work group sorter runner",
		["GET /games/{game}/pieces/{piece}/news"] = "read work looker sorter runner",
		["PUT /games/{game}/pieces/{piece}/news"] = "work group sorter runner",
		["GET /games/{game}/computers"] = "read work looker sorter runner",
		["PUT /games/{game}/computers/{computer}"] = "work group sorter runner",
		["DELETE /games/{game}/computers/{computer}"] = "work group sorter runner",
		["GET /games/{game}/log"] = "read work looker sorter runner",
		["POST /games/{game}/log"] = "work group sorter runner",
		["PUT /games/{game}/log/only-fixes"] = "runner",
		["PUT /games/{game}/log/{entry:int}/over"] = "work group sorter runner",
		["GET /games/{game}/pictures/{hash}"] = "read work looker sorter runner",
		["PUT /games/{game}/pictures/{hash}"] = "work suggest sorter runner",
		["GET /games/{game}/openers"] = "read work looker sorter runner",
		["PUT /games/{game}/openers"] = "owner boss runner",
		// The last, as nothing is open to somebody after that
		["POST /sign-out"] = "boss adder looker sorter runner guest",
	};

	[Test]
	public async Task Every_route_is_listed_here()
	{
		await using var running = await Running.Start();
		RoutesOf(running).Select(static route => route.Name).ShouldBe(Opens.Keys, ignoreOrder: true);
	}

	[Test]
	[Arguments(null)]
	[Arguments("owner")]
	[Arguments("send")]
	[Arguments("trusted")]
	[Arguments("version")]
	[Arguments("read")]
	[Arguments("work")]
	[Arguments("report")]
	[Arguments("sort")]
	[Arguments("suggest")]
	[Arguments("group")]
	[Arguments("delete")]
	public async Task A_key_opens_what_it_is_for_and_nothing_else(string? kind)
	{
		await using var running = await Running.Start();
		using var caller = kind is "report" or "sort" or "suggest" or "group" or "delete" ? running.WithKey(await running.KeyWith(kind)) : running.Caller(kind);
		caller.BaseAddress = running.Address;
		foreach (var (at, (name, method, path)) in RoutesOf(running).Index())
		{
			var isOpen = Opens[name] == "anybody" || (kind is not null && Opens[name].Split(' ').Contains(kind));
			// From somewhere else now and then, as a stranger may only ask so often
			using var request = new HttpRequestMessage(new HttpMethod(method), path) { Headers = { { "X-Forwarded-For", $"203.0.113.{at / 50}" } } };
			using var answer = await caller.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			(answer.StatusCode == HttpStatusCode.Unauthorized).ShouldBe(!isOpen, $"{name} with {kind ?? "no"} key: {answer.StatusCode}");
			answer.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError, name);
		}
	}

	[Test]
	[Arguments("boss")]
	[Arguments("adder")]
	[Arguments("looker")]
	[Arguments("sorter")]
	[Arguments("runner")]
	[Arguments("guest")]
	public async Task A_person_may_do_what_they_are_there_for_and_nothing_else(string who)
	{
		await using var running = await Running.WithGitHub();
		await running.Invite("anna", isOwner: true);
		await running.Invite("Bert", addsGames: true);
		foreach (var (role, name) in ((string, string)[])[("look", "cleo"), ("sort", "dora"), ("run", "emil")])
			await running.Join("snail", name, role);
		await running.Invite("fred");
		using var browser = await running.SignedIn(who switch { "boss" => "anna", "adder" => "Bert", "looker" => "cleo", "sorter" => "dora", "runner" => "emil", _ => "fred" });
		foreach (var (name, method, path) in RoutesOf(running).OrderBy(static route => route.Name == "POST /sign-out"))
		{
			using var request = new HttpRequestMessage(new HttpMethod(method), path);
			using var answer = await browser.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			(answer.StatusCode == HttpStatusCode.Unauthorized).ShouldBe(Opens[name] != "anybody" && !Opens[name].Split(' ').Contains(who), $"{name} by the {who}: {answer.StatusCode}");
			answer.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError, name);
		}
	}

	[Test]
	public async Task The_key_of_one_game_opens_no_other_and_says_nothing_of_which_there_are()
	{
		await using var running = await Running.Start();
		await running.Register("moth");

		foreach (var (about, expected) in ((string, HttpStatusCode)[])[("snail", HttpStatusCode.OK), ("moth", HttpStatusCode.Unauthorized), ("nothing-at-all", HttpStatusCode.Unauthorized)])
		{
			using var reader = running.Caller("read", about: about);
			(await reader.GetAsync("bugs")).StatusCode.ShouldBe(expected, about);
		}
	}

	[Test]
	public async Task An_old_key_goes_on_working_beside_a_new_one_until_it_is_deleted()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var first = running.Caller("read");
		using var second = running.WithKey((await running.MakeKey("snail", "read")).Key);
		var (id, key) = await running.MakeKey("snail", "read");
		using var third = running.WithKey(key);
		await running.Close();
		await running.Open();
		foreach (var caller in (HttpClient[])[first, second, third])
			(await caller.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);

		(await owner.DeleteAsync($"games/snail/keys/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		(await third.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
		(await first.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
		// Neither the list nor what is on the disk has a key in it
		(await owner.GetStringAsync("games/snail/keys")).ShouldNotContain("cairnel_");
		File.ReadAllText(running.InGame("keys.json")).ShouldNotContain("cairnel_");
	}

	[Test]
	[Arguments("..%2Fsnail")]
	[Arguments("Snail")]
	[Arguments("s")]
	public async Task A_game_is_called_nothing_that_could_be_another_folder(string name)
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PutAsJsonAsync($"games/{name}", new { title = "A game" })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task A_game_outlasts_the_server_with_what_is_said_of_it()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		const string files = "https://example.com/snail/blob/main/{path}";
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail", files })).StatusCode.ShouldBe(HttpStatusCode.OK);
		// What doesn't say where its files are leaves that as it is
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail Post", room = new { bugs = 5 } })).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();

		var game = (await owner.GetFromJsonAsync<JsonElement[]>("games"))!.ShouldHaveSingleItem();
		(game.GetProperty("name").GetString(), game.GetProperty("title").GetString(), game.GetProperty("room").GetProperty("bugs").GetInt32()).ShouldBe(("snail", "Snail Post", 5));
		game.GetProperty("files").GetString().ShouldBe(files);
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail Post", files = "" })).StatusCode.ShouldBe(HttpStatusCode.OK);
		game = (await owner.GetFromJsonAsync<JsonElement[]>("games"))!.Single();
		game.TryGetProperty("files", out _).ShouldBeFalse();
		game.GetProperty("room").GetProperty("bugs").GetInt32().ShouldBe(5);
	}

	[Test]
	[Arguments("javascript:alert(1)//a/b/{path}")]
	[Arguments("http://example.com/{path}")]
	[Arguments("https://example.com{path}")]
	[Arguments("https://{path}/a/b")]
	[Arguments("https://example.com/snail/")]
	public async Task The_files_of_a_game_are_nowhere_but_at_an_address_that_a_link_can_go_to(string files)
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail", files })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
	}

	[Test]
	public async Task Whoever_guesses_at_keys_is_soon_turned_away_and_the_work_goes_on()
	{
		await using var running = await Running.Start();
		using var stranger = running.WithKey("cairnel_read_guess");
		using var reader = running.Caller("read");

		var answers = await Task.WhenAll(Enumerable.Range(0, 80).Select(async _ => (await stranger.GetAsync("bugs")).StatusCode));

		answers.ShouldContain(HttpStatusCode.TooManyRequests);
		(await reader.GetAsync("bugs")).StatusCode.ShouldBe(HttpStatusCode.OK);
	}

	[Test]
	[Arguments("POST", "sessions/0b6d1f0c9a5e4f7e8d3c2b1a09f8e7d6", true)]
	[Arguments("POST", "bugs", true)]
	[Arguments("GET", "bugs", false)]
	public async Task A_game_in_a_browser_can_send_and_nothing_else(string method, string path, bool isLet)
	{
		await using var running = await Running.Start();
		using var browser = running.Caller(null, about: "snail");
		browser.BaseAddress = new Uri(running.Address, "games/snail/");
		using var ask = new HttpRequestMessage(HttpMethod.Options, path) { Headers = { { "Origin", "https://game.example.com" }, { "Access-Control-Request-Method", method }, { "Access-Control-Request-Headers", "authorization,content-type" } } };

		using var answer = await browser.SendAsync(ask);

		answer.Headers.Contains("Access-Control-Allow-Origin").ShouldBe(isLet);
	}

	private static List<(string Name, string Method, string Path)> RoutesOf(Running running) =>
		[.. ((IEndpointRouteBuilder)running.Site).DataSources.SelectMany(static source => source.Endpoints).OfType<RouteEndpoint>().Select(static route =>
		{
			var method = route.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single();
			var pattern = $"/{route.RoutePattern.RawText!.Trim('/')}";
			var path = pattern.Replace("{game}", "snail").Replace("{number:int}", "1").Replace("{topic:int}", "1").Replace("{topic}", "one").Replace("{other:int}", "2").Replace("{file:int}", "1").Replace("{evidence:int}", "1").Replace("{file}", "page.js").Replace("{suggestion:int}", "1").Replace("{id:guid}", Some.Id).Replace("{id:int}", "99").Replace("{id:long}", "99").Replace("{name}", "one").Replace("{plan}", "one").Replace("{part}", "two").Replace("{piece}", "one").Replace("{computer}", "one").Replace("{entry:int}", "99").Replace("{session}", "two").Replace("{hash}", "three");
			return ($"{method} {pattern}", method, path);
		})];
}
