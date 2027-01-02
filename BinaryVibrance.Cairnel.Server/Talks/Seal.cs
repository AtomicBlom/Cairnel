using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// What a program of the game's puts in a suggestion or an answer, which the server hands out again and never looks into. Each is in a file beside the
/// bug report that it belongs to, so that it isn't held in memory.
/// </summary>
internal static class Seal
{
	// It goes inside of something else when it is read and sent out, and there is an end to how deep that may be
	private const int Deepest = 32;

	// A file is never written over, so that whatever happens halfway leaves the last one as it was
	public static string Of(Suggestion suggestion) => $"suggestion-{suggestion.Number}-{suggestion.Version}";

	public static string Of(Message message) => $"answer-{message.Id}";

	/// <returns>How many bytes there are of it once it is written down, or null if it can't be: it is too deep, or has half a letter in it.</returns>
	public static int? LengthOf(JsonElement? contents)
	{
		if (contents is not { } there)
			return 0;
		try
		{
			using var writer = new Utf8JsonWriter(Stream.Null, new JsonWriterOptions { MaxDepth = Deepest, Encoder = FormatJson.Options.Encoder, Indented = FormatJson.Options.WriteIndented });
			there.WriteTo(writer);
			writer.Flush();
			return (int)writer.BytesCommitted;
		}
		catch (InvalidOperationException)
		{
			return null;
		}
	}
}
