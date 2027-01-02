using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Keys;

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
		&& (Others is null || (Others.Count <= MostOthers && Others.All(static other => IsShort(other, LongestOther)))) && Seal.LengthOf(Contents) <= MostSealed;

	/// <summary>It as it is kept.</summary>
	/// <param name="visitor">Who suggests it.</param>
	public Suggestion From(int number, Visitor visitor)
	{
		var by = visitor.Person?.Name;
		return new Suggestion(number, 1, DateTime.UtcNow, Text.Trim(), Title?.Trim(), Kind, Others is { Count: > 0 } ? [.. Others.Select(static other => other.Trim())] : null, by, by is null ? As : null, visitor.Decides, Sealed: Seal.LengthOf(Contents) ?? 0);
	}

	private static bool IsShort(string text, int longest) => !string.IsNullOrWhiteSpace(text) && text.Length <= longest && !text.Any(char.IsControl);
}
