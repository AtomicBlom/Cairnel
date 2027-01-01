using System.Text.Json;
using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>Files of JSON on the disk.</summary>
internal static class Json
{
	public static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllText(path), FormatJson.Options) ?? throw new JsonException($"There is nothing in {path}.");

	/// <summary>Write a file in such a way that being cut off halfway leaves the one that was there.</summary>
	public static void Write<T>(string path, T what)
	{
		var beside = $"{path}.new";
		File.WriteAllText(beside, JsonSerializer.Serialize(what, FormatJson.Options));
		File.Move(beside, path, overwrite: true);
	}
}
