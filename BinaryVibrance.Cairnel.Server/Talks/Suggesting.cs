namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody sends to be suggested.</summary>
/// <param name="Version">The version that it was made from, if it is there already.</param>
internal sealed record Suggesting(string Text, string? Title = null, IReadOnlyList<string>? Others = null, string? As = null, int Version = 0)
{
	private const int LongestText = 20_000;
	private const int LongestTitle = 200;
	private const int LongestOther = 300;
	private const int MostOthers = 6;

	public bool IsSound => !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText && (Title is null || IsShort(Title, LongestTitle))
		&& (Others is null || (Others.Count <= MostOthers && Others.All(static other => IsShort(other, LongestOther)))) && Saying.IsName(As);

	/// <summary>It as it is kept.</summary>
	/// <param name="by">Who suggests it, or null if it is a program.</param>
	public Suggestion From(int number, string? by) => new(number, 1, DateTime.UtcNow, Text.Trim(), Title?.Trim(), Others is { Count: > 0 } ? [.. Others.Select(static other => other.Trim())] : null, by, by is null ? As : null);

	private static bool IsShort(string text, int longest) => !string.IsNullOrWhiteSpace(text) && text.Length <= longest && !text.Any(char.IsControl);
}
