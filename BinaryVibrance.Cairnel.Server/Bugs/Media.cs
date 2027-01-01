namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Tells what a browser can show or play from everything else, by how it begins and not by what it is called.</summary>
internal static class Media
{
	/// <summary>What anything else is.</summary>
	public const string Nothing = "application/octet-stream";

	private const int Beginning = 12;

	/// <returns>What to say that the file is, which is nothing in particular unless it is a picture, a film or a sound.</returns>
	public static string TypeOf(Stream file)
	{
		Span<byte> start = stackalloc byte[Beginning];
		start = start[..file.ReadAtLeast(start, Beginning, throwOnEndOfStream: false)];
		file.Position = 0;
		return start switch
		{
			[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
			[0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
			[(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P'] => "image/webp",
			[(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'A', (byte)'V', (byte)'E'] => "audio/wav",
			[_, _, _, _, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'M', (byte)'4', (byte)'A', _] => "audio/mp4",
			[_, _, _, _, (byte)'f', (byte)'t', (byte)'y', (byte)'p', ..] => "video/mp4",
			[0x1A, 0x45, 0xDF, 0xA3, ..] => "video/webm",
			[(byte)'O', (byte)'g', (byte)'g', (byte)'S', ..] => "audio/ogg",
			[(byte)'f', (byte)'L', (byte)'a', (byte)'C', ..] => "audio/flac",
			[(byte)'I', (byte)'D', (byte)'3', ..] or [0xFF, 0xFB or 0xF3 or 0xF2, ..] => "audio/mpeg",
			_ => Nothing,
		};
	}
}
