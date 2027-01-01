using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format.Fields;

public sealed record NumberField : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) => value.ValueKind == JsonValueKind.Number ? null : "a number";

	internal override void Write(Utf8JsonWriter writer) => writer.WriteStringValue("number");
}
