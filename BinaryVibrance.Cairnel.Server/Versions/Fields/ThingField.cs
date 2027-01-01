using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

/// <summary>The name of a thing of some kind.</summary>
public sealed record ThingField(string Kind) : Field
{
	public override IEnumerable<string> Kinds => [Kind];

	public override string? Misses(JsonElement value, KnownVersion version) =>
		value.ValueKind == JsonValueKind.String && version.Has(Kind, value.GetString()!) ? null : $"a {Kind} that the version has";
}
