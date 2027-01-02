using BinaryVibrance.Cairnel.Server.Settled;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Questions;

/// <summary>What is to be different about a <see cref="Question"/>, or all that there is of a new one. What is null stays as it is.</summary>
/// <param name="Title">What is to be settled, in a line.</param>
/// <param name="Text">What is known about it, in Markdown.</param>
/// <param name="Tags">What it is about.</param>
/// <param name="Reports">The bug reports that it came from, which wait for it.</param>
/// <param name="Pages">The pages of what is settled that it has to do with.</param>
/// <param name="After">The questions that have to be settled first.</param>
/// <param name="Until">The day that it can wait for. One that has come is as good as none.</param>
/// <param name="As">What a program calls itself that asks it.</param>
/// <param name="Heard">The last message that a program has done something about, or nothing at all if there was none to read yet.</param>
/// <param name="Quotes">The words of a report that it came from, as they are written there, by the number of that.</param>
/// <param name="Pieces">The pieces of work that have to be in first.</param>
internal sealed record QuestionChange(
	string? Title = null, string? Text = null, IReadOnlyList<string>? Tags = null, IReadOnlyList<int>? Reports = null, IReadOnlyList<string>? Pages = null, IReadOnlyList<int>? After = null, DateOnly? Until = null, string? As = null, string? Heard = null,
	IReadOnlyDictionary<int, string>? Quotes = null, IReadOnlyList<string>? Pieces = null)
{
	private const int LongestTitle = 200;
	private const int LongestText = 50_000;
	private const int MostOfEach = 50;
	private const int LongestTag = 60;

	public bool IsSound => (Title is null || (!string.IsNullOrWhiteSpace(Title) && Title.Length <= LongestTitle && !Title.Any(char.IsControl))) && Text is not { Length: > LongestText } && Saying.IsName(As)
		&& (Tags is null || (Tags.Count <= MostOfEach && Tags.All(static tag => !string.IsNullOrWhiteSpace(tag) && tag.Length <= LongestTag && !tag.Any(char.IsControl))))
		&& (Reports is null || (Reports.Count <= MostOfEach && Reports.All(static number => number > 0))) && After is not { Count: > MostOfEach } && (Pages is null || (Pages.Count <= MostOfEach && Pages.All(static name => SettledPage.IsName(name) || SettledPage.IsPart(name))))
		&& (Pieces is null || (Pieces.Count <= MostOfEach && Pieces.All(static name => !string.IsNullOrWhiteSpace(name) && name.Length <= LongestTag + LongestTag)))
		&& (Quotes is null || (Quotes.Count <= MostOfEach && Quotes.Values.All(Suggesting.IsQuote)));

	public int Length => (Text?.Length ?? 0) + (Title?.Length ?? 0) + (Quotes?.Values.Sum(static words => words.Length) ?? 0);

	/// <summary>Whether it changes nothing that the question says.</summary>
	internal bool IsOnlyHeard => this == new QuestionChange(Heard: Heard);
}
