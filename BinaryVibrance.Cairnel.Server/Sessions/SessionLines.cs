using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>The lines that a session is made of, as they are sent and as they are on the disk.</summary>
internal static class SessionLines
{
	private const int Longest = 16 << 10;

	/// <summary>Whether it is some lines of JSON, and the last of them is whole.</summary>
	public static bool AreSound(ReadOnlyMemory<byte> lines)
	{
		if (lines.IsEmpty || lines.Span[^1] != '\n')
			return false;
		try
		{
			while (!lines.IsEmpty)
			{
				var end = lines.Span.IndexOf((byte)'\n');
				if (end > Longest)
					return false;
				using var line = JsonDocument.Parse(lines[..end]);
				if (line.RootElement.ValueKind != JsonValueKind.Object)
					return false;
				lines = lines[(end + 1)..];
			}
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	/// <summary>Look at a session that an earlier run kept, and cut off a line that it was stopped in the middle of.</summary>
	/// <returns>How it begins and how many bytes there are of it, or null if it isn't one.</returns>
	public static (SessionHeading Heading, long Length)? Mend(string path)
	{
		using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
		if (SessionHeading.In(ReadSome(file, 0)) is not { } heading)
			return null;
		var from = Math.Max(0, file.Length - Longest - 1);
		var whole = from + ReadSome(file, from).AsSpan().LastIndexOf((byte)'\n') + 1;
		if (whole < file.Length)
			file.SetLength(whole);
		return (heading, whole);
	}

	/// <summary>Read from somewhere, as far as the longest line could go.</summary>
	private static byte[] ReadSome(FileStream file, long from)
	{
		var some = new byte[Math.Min(Longest + 1, file.Length - from)];
		file.Position = from;
		file.ReadExactly(some);
		return some;
	}
}
