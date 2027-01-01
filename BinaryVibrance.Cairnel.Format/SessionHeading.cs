using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>What a session's first line says to tell which it is.</summary>
public sealed record SessionHeading(string Session, string Copy, string Version)
{
	/// <summary>The names that a first line can have.</summary>
	internal static IReadOnlySet<string> Names { get; } = new HashSet<string> { "session", "copy", "version", "ours", "traits" };

	/// <summary>What some lines begin with, or null if no session begins like that.</summary>
	public static SessionHeading? In(ReadOnlySpan<byte> lines)
	{
		var end = lines.IndexOf((byte)'\n');
		if (end < 0)
			return null;
		try
		{
			using var first = JsonDocument.Parse(lines[..end].ToArray());
			return WordIn(first.RootElement, "session") is { } session && Format.Names.IsId(session)
				&& WordIn(first.RootElement, "copy") is { } copy && Format.Names.IsId(copy)
				&& WordIn(first.RootElement, "version") is { } version && Format.Names.IsVersion(version) ? new SessionHeading(session, copy, version) : null;
		}
		catch (Exception e) when (e is JsonException or InvalidOperationException)
		{
			return null;
		}
	}

	private static string? WordIn(JsonElement line, string name) =>
		line.ValueKind == JsonValueKind.Object && line.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
