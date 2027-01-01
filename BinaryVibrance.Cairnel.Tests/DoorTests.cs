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
	// Every route that there is, and the keys that open it
	private static readonly Dictionary<string, string> Opens = new()
	{
		["GET /status"] = "anybody",
		["GET /games"] = "owner",
		["PUT /games/{game}"] = "owner",
		["GET /games/{game}/keys"] = "owner",
		["POST /games/{game}/keys"] = "owner",
		["DELETE /games/{game}/keys/{id:int}"] = "owner",
		["GET /games/{game}/versions"] = "version read work",
		["GET /games/{game}/versions/{name}"] = "version read work",
		["PUT /games/{game}/versions/{name}"] = "version",
		["DELETE /games/{game}/versions/{name}"] = "version",
		["POST /games/{game}/files/missing"] = "version",
		["PUT /games/{game}/files/{hash}"] = "version",
		["GET /games/{game}/files/{hash}"] = "version read work",
		["POST /games/{game}/sessions/{session}"] = "send",
		["POST /games/{game}/sessions/forget"] = "send",
		["PUT /games/{game}/sessions/{session}/recordings/{hash}"] = "send",
		["GET /games/{game}/sessions"] = "read work",
		["GET /games/{game}/sessions/{number:int}"] = "read work",
		["GET /games/{game}/sessions/{number:int}/aside"] = "read work",
		["GET /games/{game}/sessions/{number:int}/recordings/{hash}"] = "read work",
		["DELETE /games/{game}/sessions/{number:int}"] = "work",
		["POST /games/{game}/bugs"] = "send",
		["GET /games/{game}/bugs"] = "read work",
		["GET /games/{game}/bugs/news"] = "read work",
		["GET /games/{game}/bugs/{number:int}"] = "read work",
		["GET /games/{game}/bugs/{number:int}/files/{file:int}"] = "read work",
		["DELETE /games/{game}/bugs/{number:int}"] = "work",
		["GET /games/{game}/groups"] = "read work",
		["PUT /games/{game}/groups/{name}"] = "work",
		["DELETE /games/{game}/groups/{name}"] = "work",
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
	[Arguments("version")]
	[Arguments("read")]
	[Arguments("work")]
	public async Task A_key_opens_what_it_is_for_and_nothing_else(string? kind)
	{
		await using var running = await Running.Start();
		using var caller = running.Caller(kind);
		caller.BaseAddress = running.Address;
		foreach (var (name, method, path) in RoutesOf(running))
		{
			var isOpen = Opens[name] == "anybody" || (kind is not null && Opens[name].Split(' ').Contains(kind));
			using var request = new HttpRequestMessage(new HttpMethod(method), path);
			using var answer = await caller.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			(answer.StatusCode == HttpStatusCode.Unauthorized).ShouldBe(!isOpen, $"{name} with {kind ?? "no"} key: {answer.StatusCode}");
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
		(await owner.PutAsJsonAsync("games/snail", new { title = "Snail Post", room = new { bugs = 5 } })).StatusCode.ShouldBe(HttpStatusCode.OK);
		await running.Close();
		await running.Open();

		var game = (await owner.GetFromJsonAsync<JsonElement[]>("games"))!.ShouldHaveSingleItem();
		(game.GetProperty("name").GetString(), game.GetProperty("title").GetString(), game.GetProperty("room").GetProperty("bugs").GetInt32()).ShouldBe(("snail", "Snail Post", 5));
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
			var path = pattern.Replace("{game}", "snail").Replace("{number:int}", "1").Replace("{file:int}", "1").Replace("{id:int}", "99").Replace("{name}", "one").Replace("{session}", "two").Replace("{hash}", "three");
			return ($"{method} {pattern}", method, path);
		})];
}
