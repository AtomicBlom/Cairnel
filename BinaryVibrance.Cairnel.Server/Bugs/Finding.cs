namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What came of trying a bug report in the game.</summary>
/// <param name="Text">What was done, and what was seen.</param>
public sealed record Finding(Outcome Outcome, string Text)
{
	private const int LongestText = 20_000;

	internal bool IsSound => Text.Length is > 0 and <= LongestText;
}
