using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format.Fields;

/// <summary>Whether something is so.</summary>
public sealed record YesField : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) => value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : "true or false";

	internal override void Write(Utf8JsonWriter writer) => writer.WriteStringValue("yes");
}
