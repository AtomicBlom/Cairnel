using System.Net;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Somebody at a browser. It keeps the cookies that it is given, and says of each request which page it is from, as they all do.</summary>
internal sealed class Browser : HttpClient
{
	private readonly Jar _jar;

	/// <summary>The cookies that it has.</summary>
	public Dictionary<string, string> Cookies => _jar.Cookies;

	public Browser(Uri address) : this(address, new Jar())
	{
	}

	private Browser(Uri address, Jar jar) : base(jar) => (_jar, BaseAddress) = (jar, address);

	/// <summary>Another one, with the cookies that this one has now.</summary>
	public Browser Copy() => new(BaseAddress!, new Jar(_jar.Cookies));

	/// <summary>Go through signing in, with whoever the browser is signed in at GitHub as.</summary>
	/// <returns>Where that ends.</returns>
	public async Task<string> SignIn()
	{
		var at = new Uri(BaseAddress!, "/sign-in");
		for (var steps = 0; steps < 5; steps++)
		{
			using var answer = await GetAsync(at);
			if (answer.Headers.Location is not { } next)
				throw new InvalidOperationException($"{at} answered {answer.StatusCode}.");
			if (!next.IsAbsoluteUri)
				return next.ToString();
			at = next;
		}
		throw new InvalidOperationException("It goes round and round.");
	}

	// The one in .NET keeps a cookie that is only for HTTPS to itself, which a browser doesn't on its own computer
	private sealed class Jar(IEnumerable<KeyValuePair<string, string>>? cookies = null) : DelegatingHandler(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
	{
		public Dictionary<string, string> Cookies { get; } = new(cookies ?? []);

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancelled)
		{
			if (!request.Headers.Contains("Sec-Fetch-Site"))
				request.Headers.Add("Sec-Fetch-Site", "same-origin");
			if (Cookies.Count > 0)
				request.Headers.Add("Cookie", string.Join("; ", Cookies.Select(static cookie => $"{cookie.Key}={cookie.Value}")));
			var answer = await base.SendAsync(request, cancelled);
			foreach (var given in answer.Headers.TryGetValues("Set-Cookie", out var all) ? all : [])
			{
				given.ShouldContain("secure", Case.Insensitive);
				given.ShouldContain("httponly", Case.Insensitive);
				given.ShouldContain("samesite=lax", Case.Insensitive);
				// What makes a browser take it from this very server only
				given.ShouldStartWith("__Host-");
				given.ShouldContain("path=/;", Case.Insensitive);
				given.ShouldNotContain("domain=", Case.Insensitive);
				var (name, value) = given.Split(';')[0].Split('=', 2) is [var n, var v] ? (n, v) : throw new InvalidOperationException(given);
				if (value.Length == 0)
					Cookies.Remove(name);
				else
					Cookies[name] = value;
			}
			return answer;
		}
	}
}
