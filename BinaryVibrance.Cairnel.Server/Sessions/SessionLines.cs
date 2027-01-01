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
				ReadAll(line.RootElement);
				lines = lines[(end + 1)..];
			}
			return true;
		}
		catch (Exception e) when (e is JsonException or InvalidOperationException)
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

	/// <summary>
	/// A session as it is read: all that was sent, with who played it in the place of what their copy of the game goes by, as whoever knows that can have
	/// all of it deleted.
	/// </summary>
	public static byte[] ForReading(byte[] lines, string player)
	{
		var end = Array.IndexOf(lines, (byte)'\n');
		using var first = JsonDocument.Parse(lines.AsMemory(0, end));
		using var said = new MemoryStream(lines.Length);
		using (var writer = new Utf8JsonWriter(said))
		{
			writer.WriteStartObject();
			writer.WriteString("player", player);
			foreach (var part in first.RootElement.EnumerateObject().Where(static part => part.Name is not ("copy" or "player")))
				part.WriteTo(writer);
			writer.WriteEndObject();
		}
		said.Write(lines.AsSpan(end));
		return said.ToArray();
	}

	/// <summary>Read every word in it. Half a letter is only found out by that, and whoever reads it later would stumble.</summary>
	private static void ReadAll(JsonElement said)
	{
		switch (said.ValueKind)
		{
			case JsonValueKind.String:
				_ = said.GetString();
				break;
			case JsonValueKind.Array:
				foreach (var one in said.EnumerateArray())
					ReadAll(one);
				break;
			case JsonValueKind.Object:
				foreach (var part in said.EnumerateObject())
				{
					_ = part.Name;
					ReadAll(part.Value);
				}
				break;
		}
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
