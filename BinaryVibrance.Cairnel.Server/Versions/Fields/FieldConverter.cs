using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

/// <summary>Reads what a version says of a field: <c>"number"</c>, <c>["won", "lost"]</c>, <c>{ "thing": "boss" }</c> or <c>{ "several": "word" }</c>.</summary>
internal sealed class FieldConverter : JsonConverter<Field>
{
	private const string Known = "A field is \"word\", \"number\", \"time\", \"yes\", \"recording\", a list of words, { \"thing\": a kind } or { \"several\": a field }.";

	public override Field Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Of(JsonElement.ParseValue(ref reader), isInside: false);

	// A version is kept as it came, so it is only ever read
	public override void Write(Utf8JsonWriter writer, Field value, JsonSerializerOptions options) => throw new NotSupportedException();

	private static Field Of(JsonElement said, bool isInside) => said.ValueKind switch
	{
		JsonValueKind.String => said.GetString() switch
		{
			"word" => new WordField(),
			"number" => new NumberField(),
			"time" => new TimeField(),
			"yes" => new YesField(),
			"recording" => new RecordingField(),
			_ => throw new JsonException(Known),
		},
		JsonValueKind.Array when said.GetArrayLength() > 0 && said.EnumerateArray().All(static word => word.ValueKind == JsonValueKind.String) =>
			new OneOfField([.. said.EnumerateArray().Select(static word => word.GetString()!)]),
		JsonValueKind.Object when said.GetPropertyCount() == 1 => said.EnumerateObject().First() switch
		{
			{ Name: "thing", Value: { ValueKind: JsonValueKind.String } kind } => new ThingField(kind.GetString()!),
			{ Name: "several", Value: var of } when !isInside => new SeveralField(Of(of, isInside: true)),
			_ => throw new JsonException(Known),
		},
		_ => throw new JsonException(Known),
	};
}
