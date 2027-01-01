using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Asks GitHub who somebody is.</summary>
internal sealed partial class GitHub(GitHubSettings? settings) : IDisposable
{
	private readonly HttpClient _http = new()
	{
		BaseAddress = new Uri($"{(settings?.Api ?? GitHubSettings.PublicApi).TrimEnd('/')}/"),
		Timeout = TimeSpan.FromSeconds(10),
		// It answers nobody who doesn't say what they are
		DefaultRequestHeaders = { UserAgent = { new ProductInfoHeaderValue("Cairnel", "1") }, Accept = { new MediaTypeWithQualityHeaderValue("application/json") } },
	};

	/// <summary>Who has a name now.</summary>
	/// <returns>Null if nobody does, or it isn't a person.</returns>
	public async Task<Account?> Find(string name, CancellationToken cancelled)
	{
		if (!Name().IsMatch(name))
			return null;
		using var ask = new HttpRequestMessage(HttpMethod.Get, $"users/{name}");
		// It answers whoever it knows far more often than everybody else
		if (settings is not null)
			ask.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.Id}:{settings.Secret}")));
		return await Ask(ask, cancelled);
	}

	/// <summary>Who let the server have this.</summary>
	public async Task<Account?> WhoGave(string token, CancellationToken cancelled)
	{
		using var ask = new HttpRequestMessage(HttpMethod.Get, "user") { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } };
		return await Ask(ask, cancelled);
	}

	public void Dispose() => _http.Dispose();

	private async Task<Account?> Ask(HttpRequestMessage ask, CancellationToken cancelled)
	{
		using var answer = await _http.SendAsync(ask, cancelled);
		if (answer.StatusCode == HttpStatusCode.NotFound)
			return null;
		var said = await answer.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>(cancelled);
		return said.GetProperty("type").GetString() == "User" ? new Account(said.GetProperty("id").GetInt64(), said.GetProperty("login").GetString()!) : null;
	}

	// It becomes part of an address
	[GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,99}\z")]
	private static partial Regex Name();
}
