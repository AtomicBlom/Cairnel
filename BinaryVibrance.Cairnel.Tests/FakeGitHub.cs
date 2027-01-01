using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What of GitHub a server needs for somebody to sign in, on this computer.</summary>
internal sealed class FakeGitHub : IAsyncDisposable
{
	public const string Id = "the-server";
	public const string Secret = "what only the server knows";

	// It answers somebody whom it doesn't know as well, but only so often
	private static readonly string Known = $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Id}:{Secret}"))}";

	private readonly WebApplication _site;
	private readonly ConcurrentDictionary<string, (string Challenge, string Back, string Who)> _codes = new();
	private readonly ConcurrentDictionary<string, string> _tokens = new();

	/// <summary>Everybody there is, by what they are called now.</summary>
	public ConcurrentDictionary<string, long> People { get; } = new(StringComparer.OrdinalIgnoreCase) { ["anna"] = 11, ["Bert"] = 12, ["cleo"] = 13, ["dora"] = 14, ["emil"] = 15, ["fred"] = 16 };

	/// <summary>Who is signed in there, in the browser of whoever comes.</summary>
	public string Who { get; set; } = "anna";

	/// <summary>What the server last asked to be let see.</summary>
	public string? Scope { get; private set; }

	public Uri Address { get; }

	private FakeGitHub(WebApplication site) => (_site, Address) = (site, new Uri(site.Urls.Single()));

	public static async Task<FakeGitHub> Start()
	{
		var builder = WebApplication.CreateSlimBuilder();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Logging.ClearProviders();
		var site = builder.Build();
		FakeGitHub? self = null;
		site.MapGet("/login/oauth/authorize", (HttpRequest request) => self!.Authorize(request.Query));
		site.MapPost("/login/oauth/access_token", async (HttpRequest request) => self!.Exchange(await request.ReadFormAsync()));
		site.MapGet("/user", (HttpRequest request) => self!._tokens.TryGetValue($"{request.Headers.Authorization}", out var who) ? self.Tell(who) : Results.Unauthorized());
		site.MapGet("/users/{name}", (HttpRequest request, string name) => request.Headers.UserAgent.Count == 0 || request.Headers.Authorization != Known ? Results.StatusCode(StatusCodes.Status403Forbidden) : self!.Tell(name));
		await site.StartAsync();
		return self = new FakeGitHub(site);
	}

	public ValueTask DisposeAsync() => _site.DisposeAsync();

	private IResult Authorize(IQueryCollection asked)
	{
		if (asked["client_id"] != Id || asked["code_challenge_method"] != "S256" || !$"{asked["redirect_uri"]}".EndsWith("/sign-in/back", StringComparison.Ordinal))
			return Results.BadRequest();
		Scope = asked["scope"];
		var code = Guid.NewGuid().ToString("N");
		_codes[code] = ($"{asked["code_challenge"]}", $"{asked["redirect_uri"]}", Who);
		return Results.Redirect(QueryHelpers.AddQueryString($"{asked["redirect_uri"]}", new Dictionary<string, string?> { ["code"] = code, ["state"] = asked["state"] }));
	}

	// A code works once, and only for whoever asked for it
	private IResult Exchange(IFormCollection given)
	{
		if (given["client_id"] != Id || given["client_secret"] != Secret || !_codes.TryRemove($"{given["code"]}", out var code) || given["redirect_uri"] != code.Back
			|| WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes($"{given["code_verifier"]}"))) != code.Challenge)
			return Results.Json(new { error = "bad_verification_code" });
		var token = Guid.NewGuid().ToString("N");
		_tokens[$"Bearer {token}"] = code.Who;
		return Results.Json(new { access_token = token, token_type = "bearer", scope = "" });
	}

	private IResult Tell(string name) => name == "a-company" ? Results.Json(new { login = name, id = 99, type = "Organization" })
		: People.Keys.FirstOrDefault(one => string.Equals(one, name, StringComparison.OrdinalIgnoreCase)) is { } called ? Results.Json(new { login = called, id = People[called], type = "User" }) : Results.NotFound();
}
