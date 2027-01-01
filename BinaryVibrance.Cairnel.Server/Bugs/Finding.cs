namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What came of trying a bug report in the game.</summary>
/// <param name="Text">What was done, and what was seen or heard.</param>
/// <param name="Version">The version that it was tried in.</param>
public sealed record Finding(Outcome Outcome, string Text, string? Version = null)
{
	private const int LongestText = 20_000;
	private const int LongestVersion = 100;

	internal bool IsSound => Text.Length is > 0 and <= LongestText && Version is not { Length: 0 or > LongestVersion };
}
