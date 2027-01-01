using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format.Fields;

/// <summary>How long something took, or how far into something it was, in seconds.</summary>
public sealed record TimeField : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) =>
		value.ValueKind == JsonValueKind.Number && value.GetDouble() >= 0 ? null : "a time in seconds";

	internal override void Write(Utf8JsonWriter writer) => writer.WriteStringValue("time");
}
