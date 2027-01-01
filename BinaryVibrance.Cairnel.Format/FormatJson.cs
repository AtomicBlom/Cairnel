using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>How versions and their files are read and written as JSON.</summary>
public static class FormatJson
{
	public static JsonSerializerOptions Options { get; } = Make();

	/// <summary>Have some options read and write in the same way.</summary>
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

	private static JsonSerializerOptions Make()
	{
		var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
		Set(options);
		options.MakeReadOnly(populateMissingResolver: true);
		return options;
	}
}
