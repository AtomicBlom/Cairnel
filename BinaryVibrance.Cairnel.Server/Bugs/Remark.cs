namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>
/// What somebody says of a bug report or a group of them as they close it, or of a report as they open
/// it again.
/// </summary>
internal sealed record Remark(string Text)
{
	private const int LongestText = 20_000;

	public bool IsSound => !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText;
}
