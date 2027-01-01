using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tools;

/// <summary>Uploads versions of a game.</summary>
public sealed class VersionUploader : IDisposable
{
	private readonly HttpClient _http;

	/// <param name="server">The address of the server. It is HTTPS, as the key goes with everything, unless it is this computer.</param>
	/// <param name="game">What the game is registered as.</param>
	/// <param name="key">A key of the kind <c>version</c>.</param>
	public VersionUploader(Uri server, string game, string key)
	{
		if (!server.IsAbsoluteUri || (server.Scheme != Uri.UriSchemeHttps && !server.IsLoopback))
			throw new ArgumentException("Anybody on the way could read the key.", nameof(server));
		_http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
		{
			BaseAddress = new Uri(server, $"{server.AbsolutePath.TrimEnd('/')}/games/{Uri.EscapeDataString(game)}/"),
			DefaultRequestHeaders = { Authorization = new AuthenticationHeaderValue("Bearer", key.Trim()) },
		};
	}

	/// <summary>Upload a version, and whichever of its files the server hasn't got.</summary>
	/// <returns>Whether it is new there. Uploading the same one again does no harm.</returns>
	/// <exception cref="UploadException">The server won't have it.</exception>
	public async Task<bool> Upload(BuiltVersion version, CancellationToken cancelled = default)
	{
		if (version.Problems.Count > 0)
			throw new UploadException(version.Problems);
		using var asked = await _http.PostAsJsonAsync("files/missing", version.Files.Keys, cancelled);
		await Check(asked, cancelled);
		foreach (var hash in await asked.Content.ReadFromJsonAsync<string[]>(cancelled) ?? [])
		{
			using var sent = await _http.PutAsync($"files/{hash}", new ByteArrayContent(version.Files[hash]), cancelled);
			await Check(sent, cancelled);
		}
		using var put = await _http.PutAsJsonAsync($"versions/{version.Name}", version.Json, cancelled);
		if (put.StatusCode == HttpStatusCode.Conflict)
			throw new UploadException([$"The server has a version called {version.Name} with something else in it. Give this one a name of its own."]);
		await Check(put, cancelled);
		return put.StatusCode == HttpStatusCode.Created;
	}

	public void Dispose() => _http.Dispose();

	private static async Task Check(HttpResponseMessage answer, CancellationToken cancelled)
	{
		if (answer.IsSuccessStatusCode)
			return;
		throw answer.StatusCode switch
		{
			HttpStatusCode.BadRequest => new UploadException(await ProblemsIn(answer, cancelled)),
			HttpStatusCode.Unauthorized => new UploadException(["The server doesn't know that key for that game. It has to be one of the kind \"version\"."]),
			HttpStatusCode.InsufficientStorage => new UploadException(["The game has no room left for files on the server."]),
			var status => new UploadException([$"The server answered {(int)status}."]),
		};
	}

	private static async Task<IReadOnlyList<string>> ProblemsIn(HttpResponseMessage answer, CancellationToken cancelled)
	{
		try
		{
			return [.. (await answer.Content.ReadFromJsonAsync<JsonElement>(cancelled)).GetProperty("problems").EnumerateArray().Select(static problem => $"{problem}")];
		}
		catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
		{
			return ["The server can't make anything of it."];
		}
	}
}
