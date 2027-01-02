using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody sends to be said.</summary>
/// <param name="As">What a program calls itself.</param>
/// <param name="Suggestion">The number of the suggestion that it is about, if it is about one.</param>
/// <param name="Version">The version of that.</param>
internal sealed record Saying(string Text = "", string? As = null, int? Suggestion = null, int? Version = null, IReadOnlyList<Comment>? Comments = null, IReadOnlyList<Saying.Reply>? Answers = null)
{
	/// <summary>How long what is said may be.</summary>
	internal const int LongestText = 20_000;

	private const int MostComments = 50;
	private const int MostAnswers = 100;
	private const int LongestName = 40;

	public bool IsSound => (!string.IsNullOrWhiteSpace(Text) || Comments is { Count: > 0 } || Answers is { Count: > 0 }) && Text.Length <= LongestText && IsName(As) && Suggestion is null == Version is null
		&& (Comments is null || (Comments.Count <= MostComments && Comments.All(static comment => comment is { IsSound: true })))
		&& (Answers is null || (Answers.Count <= MostAnswers && Answers.All(static answer => answer is { IsSound: true }) && Answers.DistinctBy(static answer => answer.Suggestion).Count() == Answers.Count));

	/// <summary>It as it is kept.</summary>
	/// <param name="visitor">Who says it.</param>
	public Message From(string id, Visitor visitor)
	{
		var by = visitor.Person?.Name;
		return new Message(id, DateTime.UtcNow, Text.Trim(), visitor.Name, by, by is null && !visitor.Decides ? As : null, visitor.Decides, Suggestion, Version, Comments is { Count: > 0 } ? Comments : null, Answers is { Count: > 0 } ? [.. Answers.Select(static answer => new Answer(answer.Suggestion, answer.Version, answer.Says, answer.Text?.Trim()))] : null);
	}

	internal static bool IsName(string? name, int longest = LongestName) => name is null || (!string.IsNullOrWhiteSpace(name) && name.Length <= longest && !name.Any(static letter => char.IsControl(letter) || TurnsAround(letter)));

	// Those that have what comes after them read from the other side, so that a name looks like something else
	private static bool TurnsAround(char letter) => letter is '\u061C' or '\u200E' or '\u200F' or (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');

	internal sealed record Reply(int Suggestion, int Version, Says Says, string? Text = null)
	{
		public bool IsSound => Enum.IsDefined(Says) && Text is not { Length: > LongestText } && (Says != Says.Words || !string.IsNullOrWhiteSpace(Text));
	}
}
