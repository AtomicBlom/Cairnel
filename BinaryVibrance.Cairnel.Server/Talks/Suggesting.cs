using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody sends to be suggested.</summary>
/// <param name="Contents">Whatever a program of the game's makes of it, which the server hands out again and never looks into.</param>
/// <param name="Version">The version that it was made from, if it is there already.</param>
/// <param name="Settles">What a yes would change in what is settled, which is only for what is suggested about a question.</param>
/// <param name="OtherSettles">The same for some of <paramref name="Others"/>, by what those say. Each says why by itself.</param>
/// <param name="Asks">What there is to decide, as a question that it answers.</param>
/// <param name="Quote">The words of the report that it is about, as they are written there.</param>
/// <param name="After">Those that have to be answered first, as it takes for granted that they are said yes to.</param>
internal sealed record Suggesting(
	string Text, string? Title = null, string? Kind = null, IReadOnlyList<string>? Others = null, string? As = null, JsonElement? Contents = null, int Version = 0, Proposal? Settles = null, IReadOnlyDictionary<string, Proposal>? OtherSettles = null,
	string? Asks = null, string? Quote = null, IReadOnlyList<int>? After = null)
{
	/// <summary>The most letters that anything can quote of a report.</summary>
	internal const int LongestQuote = 2_000;

	private const int LongestText = 50_000;
	private const int LongestTitle = 200;
	private const int LongestOther = 300;
	private const int MostOthers = 6;
	private const int MostAfter = 20;
	private const int MostSealed = 256 << 10;

	public bool IsSound => !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText && (Title is null || IsShort(Title, LongestTitle)) && (Asks is null || IsShort(Asks, LongestTitle)) && (Quote is null || IsQuote(Quote)) && Saying.IsName(Kind) && Saying.IsName(As)
		&& (Others is null || (Others.Count <= MostOthers && Others.All(static other => IsShort(other, LongestOther)) && Others.DistinctBy(static other => other.Trim()).Count() == Others.Count)) && After is not { Count: > MostAfter } && Seal.LengthOf(Contents) <= MostSealed
		&& Settles is not { IsSound: false } && OtherSettles?.All(other => Others?.Contains(other.Key) is true && other.Value is { IsSound: true } && !string.IsNullOrWhiteSpace(other.Value.Why)) is not false;

	/// <summary>How many letters there are in it.</summary>
	public int Length => Text.Length + (Quote?.Length ?? 0) + (Settles?.Length ?? 0) + (OtherSettles?.Sum(static other => other.Value.Length) ?? 0);

	/// <summary>Whether it can be what somebody quotes of a report.</summary>
	internal static bool IsQuote(string words) => !string.IsNullOrWhiteSpace(words) && words.Length <= LongestQuote;

	/// <summary>It as it is kept.</summary>
	/// <param name="visitor">Who suggests it.</param>
	public Suggestion From(int number, Visitor visitor)
	{
		var by = visitor.Person?.Name;
		return new Suggestion(number, 1, DateTime.UtcNow, Text.Trim(), Title?.Trim(), Kind, Others is { Count: > 0 } ? [.. Others.Select(static other => other.Trim())] : null, by, by is null ? As : null, visitor.Decides, Sealed: Seal.LengthOf(Contents) ?? 0,
			Asks: Asks?.Trim(), Quote: Quote?.Trim(), After: After is { Count: > 0 } ? [.. After.Distinct().Order()] : null);
	}

	private static bool IsShort(string text, int longest) => !string.IsNullOrWhiteSpace(text) && text.Length <= longest && !text.Any(char.IsControl);
}
