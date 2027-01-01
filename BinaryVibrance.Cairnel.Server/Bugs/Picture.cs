namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Tells what a browser can show as a picture from everything else, by how it begins and not by what it is called.</summary>
internal static class Picture
{
	/// <summary>What anything else is.</summary>
	public const string Nothing = "application/octet-stream";

	private const int Beginning = 12;

	/// <returns>What to say that the file is, which is nothing in particular unless it is a picture.</returns>
	public static string TypeOf(Stream file)
	{
		Span<byte> start = stackalloc byte[Beginning];
		start = start[..file.ReadAtLeast(start, Beginning, throwOnEndOfStream: false)];
		file.Position = 0;
		return start.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]) ? "image/png"
			: start.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "image/jpeg"
			: start.StartsWith("RIFF"u8) && start.EndsWith("WEBP"u8) ? "image/webp"
			: Nothing;
	}
}
