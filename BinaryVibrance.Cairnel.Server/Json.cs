using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>How JSON is read and written, over the line and on the disk.</summary>
internal static class Json
{
	public static JsonSerializerOptions Options { get; } = Make();

	public static void Set(JsonSerializerOptions options)
	{
		options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
		options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
		options.RespectNullableAnnotations = true;
		options.RespectRequiredConstructorParameters = true;
		// A name that is spelt wrong is said to be, and not passed over
		options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
	}

	/// <summary>Write a file in such a way that being cut off halfway leaves the one that was there.</summary>
	public static void Write<T>(string path, T what)
	{
		var beside = $"{path}.new";
		File.WriteAllText(beside, JsonSerializer.Serialize(what, Options));
		File.Move(beside, path, overwrite: true);
	}

	private static JsonSerializerOptions Make()
	{
		var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
		Set(options);
		return options;
	}
}
