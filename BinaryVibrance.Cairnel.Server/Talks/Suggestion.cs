using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>Something that whoever sorts bug reports would do about one, and that somebody else decides.</summary>
/// <param name="Number">Counted from 1 for each report, and never given out again.</param>
/// <param name="Version">Counted from 1, as it can be changed. Whatever was said to an earlier one doesn't count for a later one.</param>
/// <param name="When">When this version was made.</param>
/// <param name="Text">What would be done.</param>
/// <param name="Title">The same in short, for a list.</param>
/// <param name="Kind">What sort of thing it is, in a word that the game made up.</param>
/// <param name="Others">Other ways to go about it, each in a few words.</param>
/// <param name="By">Who made it, or null if it was a program.</param>
/// <param name="As">What a program calls itself.</param>
/// <param name="IsOwners">Whether whoever made it runs the game.</param>
/// <param name="IsWithdrawn">Whether nobody has to decide about it any more.</param>
/// <param name="Sealed">How many bytes came along that the server never looks into.</param>
/// <param name="Settles">What a yes to it would change in what is settled, which only what is suggested about a question does.</param>
/// <param name="OtherSettles">The same for some of <paramref name="Others"/>, by what those say.</param>
/// <param name="Asks">What there is to decide, as a question that it answers.</param>
/// <param name="Quote">The words of the report that it is about.</param>
/// <param name="After">The suggestions that have to be answered first, as it takes for granted that they are said yes to.</param>
/// <param name="Before">What whoever runs the game knows of it, if they said something to an earlier version.</param>
public sealed record Suggestion(
	int Number, int Version, DateTime When, string Text, string? Title = null, string? Kind = null, IReadOnlyList<string>? Others = null, string? By = null, string? As = null, bool IsOwners = false, bool IsWithdrawn = false, int Sealed = 0, Settling? Settles = null,
	IReadOnlyDictionary<string, Settling>? OtherSettles = null, string? Asks = null, string? Quote = null, IReadOnlyList<int>? After = null, Earlier? Before = null)
{
	private const int LongestShort = 200;

	/// <summary>It in a line.</summary>
	internal string Short => Title ?? (Text.Length <= LongestShort ? Text : $"{Text.AsSpan(0, LongestShort - 1)}…");

	/// <summary>How many letters there are in it.</summary>
	internal int Length => Text.Length + (Title?.Length ?? 0) + (Asks?.Length ?? 0) + (Quote?.Length ?? 0) + (Others?.Sum(static other => other.Length) ?? 0) + (Settles?.Length ?? 0) + (OtherSettles?.Sum(static other => other.Value.Length) ?? 0) + (Before?.Length ?? 0);

	/// <summary>What an answer to it changes in what is settled, or null if that is nothing, or is still to be worked out.</summary>
	internal Settling? SettledBy(Answer answer) => answer.Says switch
	{
		Says.Yes => Settles,
		Says.Words => answer.Text is { } other ? OtherSettles?.GetValueOrDefault(other) : null,
		_ => null,
	};
}
