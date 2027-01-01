using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>
/// Has each value of an enum be a word. The one in .NET takes several words at once for the value that their numbers come to, and that can be one
/// that nobody made.
/// </summary>
internal sealed class WordConverter : JsonConverterFactory
{
	public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

	public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) => (JsonConverter)Activator.CreateInstance(typeof(Of<>).MakeGenericType(typeToConvert))!;

	private sealed class Of<T> : JsonConverter<T> where T : struct, Enum
	{
		private static readonly Dictionary<T, string> Words = Enum.GetValues<T>().ToDictionary(static value => value, static value => JsonNamingPolicy.CamelCase.ConvertName($"{value}"));
		private static readonly Dictionary<string, T> Values = Words.ToDictionary(static pair => pair.Value, static pair => pair.Key);

		public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
			reader.TokenType == JsonTokenType.String && Values.TryGetValue(reader.GetString()!, out var value) ? value : throw new JsonException($"It has to be one of these: {string.Join(", ", Values.Keys)}.");

		public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(Words[value]);
	}
}
