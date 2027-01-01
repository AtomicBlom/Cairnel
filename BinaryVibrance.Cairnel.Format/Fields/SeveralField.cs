using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format.Fields;

/// <summary>Any number of something else, such as what somebody carries.</summary>
public sealed record SeveralField(Field Of) : Field
{
	private const int Most = 200;

	public override IEnumerable<string> Kinds => Of.Kinds;

	public override string? Misses(JsonElement value, KnownVersion version)
	{
		if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > Most)
			return $"a list of at most {Most}";
		return value.EnumerateArray().Select(one => Of.Misses(one, version)).FirstOrDefault(static misses => misses is not null) is { } missed ? $"a list, each of it {missed}" : null;
	}

	internal override void Write(Utf8JsonWriter writer)
	{
		writer.WriteStartObject();
		writer.WritePropertyName("several");
		Of.Write(writer);
		writer.WriteEndObject();
	}
}
