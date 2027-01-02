using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server;
using Microsoft.AspNetCore.Builder;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>A server on this computer, with nothing in it but a game called snail.</summary>
internal sealed class Running : IAsyncDisposable
{
	// Below those that a system gives to whoever asks for any, so that it is still free when a server comes back to it
	private static int _port = Random.Shared.Next(20_000, 30_000);
	private readonly string _home = Path.Combine(Path.GetTempPath(), $"cairnel-{Guid.NewGuid():N}");
	private readonly Dictionary<string, string> _keys = [];
	private WebApplication? _site;
	private FakeGitHub? _gitHub;

	public Uri Address { get; private set; } = new("http://127.0.0.1:1");

	public WebApplication Site => _site ?? throw new InvalidOperationException("It is closed.");

	/// <summary>The GitHub that people sign in at, if it was started with one.</summary>
	public FakeGitHub GitHub => _gitHub ?? throw new InvalidOperationException("There is none.");

	public static Task<Running> Start() => Start(gitHub: null);

	/// <summary>The same, for people to sign in to.</summary>
	public static async Task<Running> WithGitHub() => await Start(await FakeGitHub.Start());

	private static async Task<Running> Start(FakeGitHub? gitHub)
	{
		var running = new Running { _gitHub = gitHub };
		if (gitHub is not null)
		{
			Directory.CreateDirectory(running._home);
			await File.WriteAllTextAsync(running.Inside("github.json"), JsonSerializer.Serialize(new { id = FakeGitHub.Id, secret = FakeGitHub.Secret, site = gitHub.Address.GetLeftPart(UriPartial.Authority), api = gitHub.Address.GetLeftPart(UriPartial.Authority) }));
		}
		await running.Open();
		running._keys["owner"] = File.ReadAllText(running.Inside("owner-key")).Trim();
		await running.Register("snail");
		return running;
	}

	/// <summary>Start it, where it was before if it was closed.</summary>
	/// <param name="patience">How long it waits for whoever goes quiet, if not as long as always.</param>
	public async Task Open(TimeSpan? patience = null)
	{
		var isFirst = Address.Port == 1;
		while (true)
		{
			var address = isFirst ? new Uri($"http://127.0.0.1:{Interlocked.Increment(ref _port)}") : Address;
			_site = Server.Site.Make(_home, address.ToString(), patience);
			try
			{
				await _site.StartAsync();
				Address = address;
				return;
			}
			catch (Exception e) when (isFirst && e is IOException or SocketException)
			{
				// Something else on this computer has that one
				await Close();
			}
		}
	}

	public async Task Close()
	{
		if (_site is not null)
			await _site.DisposeAsync();
		_site = null;
	}

	/// <summary>Register a game, with a key of each kind.</summary>
	public async Task Register(string game)
	{
		using var owner = Caller("owner");
		(await owner.PutAsJsonAsync($"games/{game}", new { title = game })).EnsureSuccessStatusCode();
		foreach (var kind in (string[])["send", "trusted", "version", "read", "work"])
			_keys[$"{kind} {game}"] = (await MakeKey(game, kind)).Key;
	}

	public async Task<(int Id, string Key)> MakeKey(string game, string kind)
	{
		using var owner = Caller("owner");
		var made = await (await owner.PostAsJsonAsync($"games/{game}/keys", new { kind })).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
		return (made.GetProperty("id").GetInt32(), made.GetProperty("key").GetString()!);
	}

	/// <summary>A key with scopes of its own.</summary>
	public async Task<string> KeyWith(params string[] scopes)
	{
		using var owner = Caller("owner");
		using var made = await owner.PostAsJsonAsync("games/snail/keys", new { scopes });
		return (await made.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;
	}

	/// <param name="kind">What the key is for: send, trusted, version, read or work.</param>
	public string Key(string kind) => _keys[$"{kind} snail"];

	/// <summary>Somebody who has a key, or none, and asks about a game.</summary>
	/// <param name="kind">What the key is for: owner, send, trusted, version, read or work.</param>
	public HttpClient Caller(string? kind, string game = "snail", string? about = null) =>
		WithKey(kind is null ? null : _keys[kind == "owner" ? kind : $"{kind} {game}"], kind == "owner" ? "" : $"games/{about ?? game}/");

	public HttpClient WithKey(string? key, string below = "games/snail/") => new()
	{
		BaseAddress = new Uri(Address, below),
		DefaultRequestHeaders = { Authorization = key is null ? null : new AuthenticationHeaderValue("Bearer", key) },
	};

	/// <summary>Let somebody sign in, as the owner says.</summary>
	public async Task Invite(string name, bool isOwner = false, bool addsGames = false)
	{
		using var owner = Caller("owner");
		(await owner.PostAsJsonAsync("people", new { name, isOwner, addsGames })).StatusCode.ShouldBe(HttpStatusCode.Created, name);
	}

	/// <summary>Have somebody have something to do with a game: look, sort or run.</summary>
	public async Task Join(string game, string name, string role)
	{
		using var owner = Caller("owner");
		(await owner.PostAsJsonAsync($"games/{game}/people", new { name, role })).StatusCode.ShouldBe(HttpStatusCode.Created, name);
	}

	public Browser Browser() => new(Address);

	/// <summary>A browser that somebody has signed in with.</summary>
	public async Task<Browser> SignedIn(string name)
	{
		GitHub.Who = name;
		var browser = Browser();
		(await browser.SignIn()).ShouldBe("/", name);
		return browser;
	}

	public string Inside(params ReadOnlySpan<string> names) => Path.Combine([_home, .. names]);

	public string InGame(params ReadOnlySpan<string> names) => Inside(["games", "snail", .. names]);

	public async ValueTask DisposeAsync()
	{
		await Close();
		if (_gitHub is not null)
			await _gitHub.DisposeAsync();
		Directory.Delete(_home, recursive: true);
	}
}
