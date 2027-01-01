using System.Text.Json;
using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>Files of JSON on the disk.</summary>
internal static class Json
{
	public static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllText(path), FormatJson.Options) ?? throw new JsonException($"There is nothing in {path}.");

	/// <summary>Write a file in such a way that being cut off halfway leaves the one that was there.</summary>
	/// <returns>How many bytes there are of it.</returns>
	public static long Write<T>(string path, T what)
	{
		var (beside, written) = ($"{path}.new", JsonSerializer.SerializeToUtf8Bytes(what, FormatJson.Options));
		using (var file = new FileStream(beside, FileMode.Create, FileAccess.Write, FileShare.None))
		{
			file.Write(written);
			// Whatever is written after this counts on its being there, even if the power goes
			file.Flush(flushToDisk: true);
		}
		File.Move(beside, path, overwrite: true);
		return written.Length;
	}
}
