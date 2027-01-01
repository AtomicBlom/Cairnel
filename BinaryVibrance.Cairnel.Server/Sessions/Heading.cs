using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>What the server reads of a session's first line to know which it is.</summary>
internal sealed record Heading(string Session, string Copy, string Version)
{
	/// <summary>The names that a first line can have.</summary>
	public static IReadOnlySet<string> Names { get; } = new HashSet<string> { "session", "copy", "version", "ours", "traits" };

	/// <summary>What some lines begin with, or null if no session begins like that.</summary>
	public static Heading? In(ReadOnlySpan<byte> lines)
	{
		var end = lines.IndexOf((byte)'\n');
		if (end < 0)
			return null;
		try
		{
			using var first = JsonDocument.Parse(lines[..end].ToArray());
			return WordIn(first.RootElement, "session") is { } session && Incoming.IsId(session)
				&& WordIn(first.RootElement, "copy") is { } copy && Incoming.IsId(copy)
				&& WordIn(first.RootElement, "version") is { } version && VersionStore.IsName(version) ? new Heading(session, copy, version) : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static string? WordIn(JsonElement line, string name) =>
		line.ValueKind == JsonValueKind.Object && line.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
