using System.Text.Json.Serialization;
using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody says about a few words of what was written before.</summary>
/// <param name="Quote">Those words, as they were shown.</param>
/// <param name="On">The message that they are in, or null if they are in the note that whoever sorted it wrote.</param>
public sealed record Comment(string Quote, string Text, string? On = null)
{
	private const int LongestQuote = 2_000;
	private const int LongestText = 5_000;

	[JsonIgnore]
	internal bool IsSound => Quote.Length is > 0 and <= LongestQuote && !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText && (On is null || Names.IsId(On));
}
