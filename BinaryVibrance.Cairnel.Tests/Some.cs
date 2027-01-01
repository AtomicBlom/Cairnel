using System.Net.Http.Headers;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Things that a game would send.</summary>
internal static class Some
{
	public static string Id => Guid.NewGuid().ToString("N");

	/// <summary>The first line of a session.</summary>
	public static string First(string session, string? copy = null, string version = "0.2") => $"{{\"session\":\"{session}\",\"copy\":\"{copy ?? Id}\",\"version\":\"{version}\"}}\n";

	public static MultipartFormDataContent Bug(string? id = null, string text = "It went wrong", params (string Name, byte[] What)[] files) =>
		Form(JsonSerializer.Serialize(new { id = id ?? Id, version = "0.2", made = "2027-01-01T12:00:00Z", text, about = new { Piece = "pond" } }), files);

	public static MultipartFormDataContent Form(string said, params (string Name, byte[] What)[] files)
	{
		var form = new MultipartFormDataContent { { Example.Json(said), "bug" } };
		foreach (var (name, what) in files)
			form.Add(new ByteArrayContent(what) { Headers = { ContentType = new MediaTypeHeaderValue("text/html") } }, "file", name);
		return form;
	}

	public static byte[] Png { get; } = [0x89, .. "PNG"u8, 0x0D, 0x0A, 0x1A, 0x0A, .. "and the rest"u8];
}
