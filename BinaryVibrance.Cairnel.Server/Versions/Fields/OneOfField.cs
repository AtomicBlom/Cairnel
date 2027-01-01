using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

/// <summary>One of a few words.</summary>
public sealed record OneOfField(IReadOnlyList<string> Words) : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) =>
		value.ValueKind == JsonValueKind.String && Words.Contains(value.GetString()) ? null : $"one of {string.Join(", ", Words)}";
}
