using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Questions;

/// <summary>Something that there is to settle. What is suggested about it is a change to what is settled, and a yes makes that change.</summary>
/// <param name="Number">Counted along with the bug reports and the decisions, so that no two of any of them have the same.</param>
/// <param name="Title">What is to be settled, in a line.</param>
/// <param name="Text">What is known about it, in Markdown.</param>
/// <param name="When">When the title or the text was last changed.</param>
/// <param name="Tags">What it is about.</param>
/// <param name="Reports">The bug reports that it came from, which wait for it.</param>
/// <param name="Pages">The pages of what is settled that it has to do with, and the parts of plans.</param>
/// <param name="After">The questions that have to be settled first.</param>
/// <param name="Until">The day that it can wait for.</param>
/// <param name="By">Who asked it, or null if it was a program.</param>
/// <param name="As">What a program calls itself that asked it. Nobody vouches for that.</param>
/// <param name="Closed">That it is settled, or that there is nothing to settle about it, if that is so.</param>
/// <param name="Decisions">The decisions that it came to.</param>
/// <param name="Talk">What was said about it here, and what there is to decide.</param>
/// <param name="Quotes">The words of some of <paramref name="Reports"/> that it came from, by the number of each.</param>
/// <param name="Pieces">The pieces of work that have to be in first, so that there is something to play, see or hear.</param>
public sealed record Question(
	int Number, DateTime Came, string Title, string Text, DateTime When, IReadOnlyList<string>? Tags = null, IReadOnlyList<int>? Reports = null, IReadOnlyList<string>? Pages = null,
	IReadOnlyList<int>? After = null, DateOnly? Until = null, string? By = null, string? As = null, Closing? Closed = null, IReadOnlyList<int>? Decisions = null, Talk? Talk = null,
	IReadOnlyDictionary<int, string>? Quotes = null, IReadOnlyList<string>? Pieces = null) : ITopic<Question>
{
	string? ITopic.Settled => Closed is not null ? "It has been settled or closed, so nothing comes any more of what is said about it. Open it again first." : null;

	DateTime? ITopic<Question>.Doubted => null;

	/// <inheritdoc/>
	public Question With(Talk talk) => this with { Talk = talk };

	/// <inheritdoc/>
	public Question DealtWith(string? by) => by is null && Talk is { } talk ? With(talk.Hear()) : this;

	/// <inheritdoc/>
	/// <remarks>It is settled once everything that was suggested has been said yes or no to.</remarks>
	public Question? Hear(Message message)
	{
		var talk = Talk ?? Talk.None;
		if (Closed is not null)
			return talk.Messages.Any(said => said.Id == message.Id) ? this : null;
		if (talk.Say(message) is not { } more)
			return null;
		if (ReferenceEquals(more, Talk))
			return this;
		var heard = With(more);
		return message.Answers is null || !IsAnswered(more) ? heard
			: heard with { Closed = new Closing(message.When, message.By, more.IsDeclined && Decisions is null ? "It stays as it is." : null) };
	}

	/// <inheritdoc/>
	/// <remarks>It may have been all that a question still waited for that something was decided by.</remarks>
	public Question TakenBack(Talk without) => With(without) is var now && Closed is null && Decisions is not null && IsAnswered(without) && without.Messages.LastOrDefault(static said => said.IsPersons) is { Answers: not null } last
		? now with { Closed = new Closing(last.When, last.By) } : now;

	private static bool IsAnswered(Talk talk) => talk.Suggestions.Any(static one => !one.IsWithdrawn) && talk.Suggestions.All(one => one.IsWithdrawn || talk.AnswerTo(one) is var (answer, _) && (answer.Says == Says.No || one.SettledBy(answer) is not null));

	/// <summary>It as it is among all the others: once it is closed, without all that would have stayed as it was.</summary>
	internal Question Short => Closed is null || Talk is not { } talk ? this : With(talk with { Suggestions = [.. talk.Suggestions.Select(static one => one with { Settles = one.Settles?.Short, OtherSettles = one.OtherSettles?.ToDictionary(static other => other.Key, static other => other.Value.Short), Before = one.Before?.Short })] });

	/// <summary>It with some of it changed, and the rest as it was.</summary>
	internal Question With(QuestionChange change, DateOnly today)
	{
		var isSaid = (change.Title?.Trim() is { } title && title != Title) || (change.Text?.Trim() is { } text && text != Text);
		var reports = change.Reports is { } from ? OrNone(from.Distinct()) : Reports;
		var quotes = (change.Quotes ?? Quotes)?.Where(quote => reports?.Contains(quote.Key) is true).ToDictionary(static quote => quote.Key, static quote => quote.Value.Trim());
		return this with
		{
			Title = change.Title?.Trim() ?? Title,
			Text = change.Text?.Trim() ?? Text,
			When = isSaid ? DateTime.UtcNow : When,
			Tags = change.Tags is { } tags ? OrNone(tags.Select(static tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)) : Tags,
			Reports = reports,
			Quotes = quotes is { Count: > 0 } ? quotes : null,
			Pages = change.Pages is { } pages ? OrNone(pages.Distinct()) : Pages,
			After = change.After is { } after ? OrNone(after.Distinct()) : After,
			Pieces = change.Pieces is { } pieces ? OrNone(pieces.Distinct()) : Pieces,
			Until = change.Until is { } until ? until > today ? until : null : Until,
		};
	}

	private static IReadOnlyList<T>? OrNone<T>(IEnumerable<T> all) => all.ToList() is { Count: > 0 } some ? some : null;
}
