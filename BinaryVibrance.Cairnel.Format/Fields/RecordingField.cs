using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format.Fields;

/// <summary>A file that the game sends beside the session, by the SHA-256 of what is in it.</summary>
public sealed record RecordingField : Field
{
	public override string? Misses(JsonElement value, KnownVersion version) =>
		value.ValueKind == JsonValueKind.String && Names.IsHash(value.GetString()!) ? null : "the SHA-256 of a recording";

	internal override void Write(Utf8JsonWriter writer) => writer.WriteStringValue("recording");
}
