using System.Net.Http.Headers;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>Where a game sends to, and the key that lets it.</summary>
public sealed class GameServer
{
	private readonly string _key;

	/// <summary>The address of the game on the server, ending in a slash.</summary>
	public Uri Address { get; }

	/// <param name="server">The address of the server. It is HTTPS, as the key goes with everything that is sent, unless it is this computer.</param>
	/// <param name="game">What the game is registered as.</param>
	/// <param name="key">A key of the kind <c>send</c>.</param>
	/// <exception cref="ArgumentException">Something couldn't be sent there.</exception>
	public GameServer(Uri server, string game, string key)
	{
		if (!server.IsAbsoluteUri || (server.Scheme != Uri.UriSchemeHttps && !server.IsLoopback))
			throw new ArgumentException("Anybody on the way could read the key.", nameof(server));
		ArgumentException.ThrowIfNullOrWhiteSpace(key);
		_key = key.Trim();
		Address = new Uri(server, $"{server.AbsolutePath.TrimEnd('/')}/games/{Uri.EscapeDataString(game)}/");
	}

	/// <summary>A line to it.</summary>
	internal HttpClient Connect() => new(OperatingSystem.IsBrowser() ? new HttpClientHandler() : new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(10) })
	{
		BaseAddress = Address,
		Timeout = TimeSpan.FromMinutes(5),
		DefaultRequestHeaders = { Authorization = new AuthenticationHeaderValue("Bearer", _key) },
	};
}
