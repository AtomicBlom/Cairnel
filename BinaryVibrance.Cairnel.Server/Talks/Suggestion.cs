namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>Something that whoever sorts bug reports would do about one, and that somebody else decides.</summary>
/// <param name="Number">Counted from 1 for each report, and never given out again.</param>
/// <param name="Version">Counted from 1, as it can be changed. Whatever was said to an earlier one doesn't count for a later one.</param>
/// <param name="When">When this version was made.</param>
/// <param name="Text">What would be done.</param>
/// <param name="Title">The same in short, for a list.</param>
/// <param name="Others">Other ways to go about it, each in a few words.</param>
/// <param name="By">Who made it, or null if it was a program.</param>
/// <param name="As">What a program calls itself.</param>
/// <param name="IsWithdrawn">Whether nobody has to decide about it any more.</param>
public sealed record Suggestion(int Number, int Version, DateTime When, string Text, string? Title = null, IReadOnlyList<string>? Others = null, string? By = null, string? As = null, bool IsWithdrawn = false)
{
	private const int LongestShort = 200;

	/// <summary>It in a line.</summary>
	internal string Short => Title ?? (Text.Length <= LongestShort ? Text : $"{Text.AsSpan(0, LongestShort - 1)}…");
}
