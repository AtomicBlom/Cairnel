using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Something that the player drew over the first picture. The picture is sent as it was, so that nothing in it is hidden.</summary>
/// <param name="X">Where it begins, in pixels from the picture's left. A box and a circle go from any corner to the one across from it, and an arrow points at its end.</param>
/// <param name="Y">The same from its top.</param>
/// <param name="ToX">Where it ends.</param>
/// <param name="Text">What they wrote there.</param>
public sealed record Mark(MarkShape Shape, double X, double Y, double ToX, double ToY, string Text = "")
{
	private const int LongestText = 2_000;
	private const double Furthest = 100_000;

	[JsonIgnore]
	internal bool IsSound => Text.Length <= LongestText && Enum.IsDefined(Shape) && ((double[])[X, Y, ToX, ToY]).All(static at => Math.Abs(at) <= Furthest);
}
