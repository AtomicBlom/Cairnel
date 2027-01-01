using System.Security.Cryptography;
using System.Text;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>The made-up game in the documentation, just as it is there.</summary>
internal static class Example
{
	public const string Session = "0b6d1f0c9a5e4f7e8d3c2b1a09f8e7d6";

	public static string Version => Read("version.json");

	public static string Lines => Read("session.jsonl");

	public static byte[][] Files => [Bytes("things.json"), Bytes("garden.json")];

	/// <summary>Upload it as a deploy does: whatever files the server hasn't got, and then the version.</summary>
	public static async Task Upload(Running running, string name = "0.2")
	{
		using var maker = running.Caller("version");
		foreach (var file in Files)
			(await maker.PutAsync($"files/{HashOf(file)}", new ByteArrayContent(file))).EnsureSuccessStatusCode();
		(await maker.PutAsync($"versions/{name}", Json(Version))).EnsureSuccessStatusCode();
	}

	public static StringContent Json(string text) => new(text, Encoding.UTF8, "application/json");

	public static string HashOf(byte[] what) => Convert.ToHexStringLower(SHA256.HashData(what));

	private static byte[] Bytes(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Example", name));

	private static string Read(string name) => Encoding.UTF8.GetString(Bytes(name));
}
