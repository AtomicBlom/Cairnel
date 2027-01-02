using System.Text;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody sends to be suggested.</summary>
/// <param name="Contents">Whatever a program of the game's makes of it, which the server hands out again and never looks into.</param>
/// <param name="Version">The version that it was made from, if it is there already.</param>
internal sealed record Suggesting(string Text, string? Title = null, string? Kind = null, IReadOnlyList<string>? Others = null, string? As = null, JsonElement? Contents = null, int Version = 0)
{
	private const int LongestText = 50_000;
	private const int LongestTitle = 200;
	private const int LongestOther = 300;
	private const int MostOthers = 6;
	private const int MostSealed = 256 << 10;

	public bool IsSound => !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText && (Title is null || IsShort(Title, LongestTitle)) && Saying.IsName(Kind) && Saying.IsName(As)
		&& (Others is null || (Others.Count <= MostOthers && Others.All(static other => IsShort(other, LongestOther)))) && LengthOf(Contents) <= MostSealed;

	/// <summary>It as it is kept.</summary>
	/// <param name="by">Who suggests it, or null if it is a program.</param>
	public Suggestion From(int number, string? by) => new(number, 1, DateTime.UtcNow, Text.Trim(), Title?.Trim(), Kind, Others is { Count: > 0 } ? [.. Others.Select(static other => other.Trim())] : null, by, by is null ? As : null, Sealed: LengthOf(Contents));

	/// <summary>How many bytes there are of something that the server never looks into.</summary>
	internal static int LengthOf(JsonElement? contents) => contents is { } there ? Encoding.UTF8.GetByteCount(there.GetRawText()) : 0;

	private static bool IsShort(string text, int longest) => !string.IsNullOrWhiteSpace(text) && text.Length <= longest && !text.Any(char.IsControl);
}
