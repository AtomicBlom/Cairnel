using System.Security.Cryptography;
using System.Text;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What is random in a key, and what is kept of it.</summary>
internal static class Secret
{
	/// <summary>A new key. It says what it is, so that one that turns up where it shouldn't be is known for it.</summary>
	public static string Make(string what) => $"cairnel_{what}_{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24))}";

	/// <summary>A key is too long to guess, so its hash gives nothing away. It also makes all of them equally long to compare.</summary>
	public static byte[] HashOf(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));

	/// <summary>The hash of the key that came with a request, whether there was one or not.</summary>
	public static byte[] HashIn(HttpRequest request)
	{
		const string bearer = "Bearer ";
		var said = request.Headers.Authorization.ToString();
		return HashOf(said.StartsWith(bearer, StringComparison.OrdinalIgnoreCase) ? said[bearer.Length..].Trim() : "");
	}
}
