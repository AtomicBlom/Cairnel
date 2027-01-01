using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

public sealed record NumberField : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) => value.ValueKind == JsonValueKind.Number ? null : "a number";
}
