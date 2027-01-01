using System.Text.Json;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>
/// Something that the player drew over the first picture of a bug report. Send the picture without it: the server's page draws it, and
/// can take it away again, so that it never hides what is under it.
/// </summary>
/// <param name="X">Where it begins, in pixels from the picture's left. A box and a circle go from any corner to the one across from it, and an arrow points at its end.</param>
/// <param name="Y">The same from its top.</param>
/// <param name="ToX">Where it ends.</param>
/// <param name="Text">What they wrote there.</param>
public sealed record Mark(MarkShape Shape, double X, double Y, double ToX, double ToY, string Text = "")
{
	// The server takes no more than this
	internal const int Most = 50;
	private const int LongestText = 2_000;

	internal void Write(Utf8JsonWriter writer)
	{
		writer.WriteStartObject();
		writer.WriteString("shape", Shape switch { MarkShape.Circle => "circle", MarkShape.Arrow => "arrow", _ => "box" });
		writer.WriteNumber("x", X);
		writer.WriteNumber("y", Y);
		writer.WriteNumber("toX", ToX);
		writer.WriteNumber("toY", ToY);
		writer.WriteString("text", Text.Length <= LongestText ? Text : Text[..LongestText]);
		writer.WriteEndObject();
	}
}
