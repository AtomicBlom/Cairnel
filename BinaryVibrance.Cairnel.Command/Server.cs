using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>A game's server, as far as the key goes that this computer has.</summary>
internal sealed class Server : IDisposable
{
	public static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

	// It says something every 20 seconds, if only that it is there
	private static readonly TimeSpan Silence = TimeSpan.FromSeconds(60);

	// It never goes where it is sent, as the key would go along
	private readonly HttpClient _http;

	private Server(Uri address, string key, string game, Release release, TextWriter notices)
	{
		var its = new Uri(address, $"{address.AbsolutePath.TrimEnd('/')}/games/{game}/");
		// Every server has those, and there are never many
		_http = new HttpClient(new Comparing(release, new Uri(its, "openers"), notices) { InnerHandler = new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(10) } }) { BaseAddress = its };
		_http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
	}

	/// <summary>The one that a file names, with the address on one line and the key on the next.</summary>
	/// <param name="release">What is asking.</param>
	/// <param name="notices">Where it is said that there is a newer command.</param>
	public static Server In(string file, string game, Release release, TextWriter notices)
	{
		if (!File.Exists(file))
			throw new Trouble($"There is no {file}. It has the server's address on its first line, and on its second a key for Sorting and fixing that somebody made for this computer under People and keys.");
		// Neither is ever said, as what a command says is kept
		return File.ReadAllLines(file) is [var address, var key, ..] && Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) && key.Trim() is { Length: > 0 } trimmed && trimmed.All(char.IsAscii)
			? new Server(uri, trimmed, game, release, notices)
			: throw new Trouble($"{file} has to have the server's https address on its first line, and a key on its second.");
	}

	public void Dispose() => _http.Dispose();

	public async Task<T> Get<T>(string path) => await Ask<T>(HttpMethod.Get, path);

	/// <summary>The same, or null if it isn't there.</summary>
	public async Task<T?> Find<T>(string path) where T : class
	{
		using var response = await _http.GetAsync(path);
		if (response.StatusCode == HttpStatusCode.NotFound)
			return null;
		await Check(response);
		return await response.Content.ReadFromJsonAsync<T>(Format);
	}

	public async Task<T> Ask<T>(HttpMethod method, string path, object? what = null)
	{
		using var response = await Send(method, path, what is null ? null : JsonContent.Create(what, options: Format));
		return (await response.Content.ReadFromJsonAsync<T>(Format))!;
	}

	/// <summary>Ask for something that there may be none of.</summary>
	/// <returns>It, or null if there is none just now.</returns>
	public async Task<T?> AskFor<T>(string path, object what) where T : class
	{
		using var response = await Send(HttpMethod.Post, path, JsonContent.Create(what, options: Format));
		return response.StatusCode == HttpStatusCode.NoContent ? null : await response.Content.ReadFromJsonAsync<T>(Format);
	}

	public async Task Do(HttpMethod method, string path, object? what = null) => (await Send(method, path, what is null ? null : JsonContent.Create(what, options: Format))).Dispose();

	/// <returns>The number that it has.</returns>
	public async Task<int> Lodge(object bug, IReadOnlyList<string> files)
	{
		using var form = await FormOf("bug", bug, files);
		using var response = await Send(HttpMethod.Post, "bugs", form);
		return int.Parse(await response.Content.ReadAsStringAsync());
	}

	/// <summary>Say what came of trying a bug report, or of putting it right, with what shows it.</summary>
	public async Task Show(int report, object finding, IReadOnlyList<string> files)
	{
		using var form = await FormOf("finding", finding, files);
		(await Send(HttpMethod.Post, $"bugs/{report}/evidence", form)).Dispose();
	}

	/// <summary>Write a group.</summary>
	/// <param name="was">The version that was changed, or 0 for a new one.</param>
	/// <param name="heard">The last message about it that something has come of, or null if this has nothing to do with that.</param>
	/// <returns>It as it is now, or null if somebody else has changed it first.</returns>
	public async Task<Group?> Put(string name, int was, string text, string? heard)
	{
		using var request = new HttpRequestMessage(HttpMethod.Put, $"groups/{name}?was={was}{(heard is null ? "" : $"&heard={heard}")}") { Content = new StringContent(text, Encoding.UTF8, "text/markdown") };
		using var response = await _http.SendAsync(request);
		if (response.StatusCode == HttpStatusCode.Conflict)
			return null;
		await Check(response);
		return await response.Content.ReadFromJsonAsync<Group>(Format);
	}

	/// <summary>Keep a file that the server has.</summary>
	public async Task Save(string path, string to)
	{
		using var response = await _http.GetAsync(path, HttpCompletionOption.ResponseHeadersRead);
		await Check(response);
		await using var file = File.Create(to);
		await response.Content.CopyToAsync(file);
	}

	/// <summary>Have the server keep a picture.</summary>
	/// <param name="hash">The SHA-256 of what is in it.</param>
	public async Task Put(string hash, byte[] picture) => (await Send(HttpMethod.Put, $"pictures/{hash}", new ByteArrayContent(picture))).Dispose();

	/// <summary>Hear of what is new, for as long as the line is up: at once, and then each time that something has changed.</summary>
	public async IAsyncEnumerable<string> News()
	{
		using var response = await _http.GetAsync("bugs/news", HttpCompletionOption.ResponseHeadersRead);
		await Check(response);
		await using var stream = await response.Content.ReadAsStreamAsync();
		using var patience = new CancellationTokenSource(Silence);
		await foreach (var item in SseParser.Create(stream).EnumerateAsync(patience.Token))
		{
			patience.CancelAfter(Silence);
			yield return item.EventType;
		}
	}

	private static async Task<MultipartFormDataContent> FormOf(string name, object what, IReadOnlyList<string> files)
	{
		var form = new MultipartFormDataContent { { new StringContent(JsonSerializer.Serialize(what, Format), Encoding.UTF8, "application/json"), name } };
		foreach (var file in files)
			form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(file)), "file", Path.GetFileName(file));
		return form;
	}

	private async Task<HttpResponseMessage> Send(HttpMethod method, string path, HttpContent? content)
	{
		using var request = new HttpRequestMessage(method, path) { Content = content };
		var response = await _http.SendAsync(request);
		await Check(response);
		return response;
	}

	private static async Task Check(HttpResponseMessage response)
	{
		if (response.IsSuccessStatusCode)
			return;
		// It may be there again in a moment, as while it is updated
		if (response.StatusCode is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout or HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout)
			throw new HttpRequestException(null, null, response.StatusCode);
		var problems = response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.Forbidden or HttpStatusCode.RequestEntityTooLarge ? await ProblemsIn(response) : null;
		throw new Trouble(problems ?? response.StatusCode switch
		{
			HttpStatusCode.Unauthorized => "This computer's key can't do that. Whoever runs the game can make one that can, under People and keys.",
			HttpStatusCode.Forbidden => "Only whoever runs the game can do that, once they have signed in.",
			HttpStatusCode.Conflict => "Somebody else has changed it meanwhile. Look at it again.",
			HttpStatusCode.NotFound => "The server has nothing like that. It may be gone, or the server may be older than this command.",
			_ => $"The server didn't do it: {(int)response.StatusCode}.",
		});
	}

	private static async Task<string?> ProblemsIn(HttpResponseMessage response)
	{
		try
		{
			return (await response.Content.ReadFromJsonAsync<Problems>(Format))?.All is { Count: > 0 } all ? string.Join('\n', all) : null;
		}
		catch (Exception e) when (e is JsonException or NotSupportedException)
		{
			return null;
		}
	}

	/// <summary>Looks at every answer for whether the server goes together with this command, and does so before anything is changed there.</summary>
	/// <param name="something">What can be asked for only to hear which server it is.</param>
	private sealed class Comparing(Release release, Uri something, TextWriter notices) : DelegatingHandler
	{
		private bool _isCompared, _isTold;

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancelled)
		{
			if (!_isCompared && request.Method != HttpMethod.Get)
			{
				using var first = new HttpRequestMessage(HttpMethod.Get, something);
				first.Headers.Authorization = request.Headers.Authorization;
				using var answer = await base.SendAsync(first, cancelled);
				Compare(answer);
			}
			var response = await base.SendAsync(request, cancelled);
			Compare(response);
			return response;
		}

		private void Compare(HttpResponseMessage response)
		{
			var (theirs, oldest) = (VersionIn(response, "Cairnel-Version"), VersionIn(response, "Cairnel-Oldest-Command"));
			// Whoever isn't let in isn't told, and something else may answer for a server that is away
			if (theirs is null && !response.IsSuccessStatusCode)
				return;
			_isCompared = true;
			if (release.Hindrance(theirs, oldest) is { } hindrance)
			{
				response.Dispose();
				throw new Trouble(hindrance);
			}
			if (!_isTold && release.Notice(theirs!) is { } notice)
				notices.WriteLine(notice);
			_isTold = true;
		}

		private static Version? VersionIn(HttpResponseMessage response, string header) => response.Headers.TryGetValues(header, out var values) && Version.TryParse(values.First(), out var version) && version.Build >= 0 ? version : null;
	}

	private sealed record Problems([property: JsonPropertyName("problems")] IReadOnlyList<string>? All);
}
