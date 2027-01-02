using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>A bug report that the server has.</summary>
/// <param name="Number">What everybody calls it. No two of a game ever have the same.</param>
/// <param name="Came">When it got here.</param>
/// <param name="Sender">Which key it came with, or null if it came before that was written down.</param>
/// <param name="Confirmed">Who said that it is to be dealt with.</param>
/// <param name="Evidence">What was found when it was tried, before it was fixed and after, oldest first.</param>
/// <param name="Sorting">What whoever sorts them made of it, if they have said anything.</param>
/// <param name="Closed">That it has been dealt with, if it has.</param>
/// <param name="Objections">Each time that somebody said that it isn't right yet, oldest first.</param>
/// <param name="SameAs">The report that is about the same thing and stands for this one as well, if there is one. That one never has another.</param>
/// <param name="Talk">What was said about it here, and what there is to decide.</param>
public sealed record KeptBug(int Number, DateTime Came, Bug Bug, IReadOnlyList<BugFile> Files, Sender? Sender = null, Confirmation? Confirmed = null, IReadOnlyList<Evidence>? Evidence = null, Sorting? Sorting = null, Closing? Closed = null, IReadOnlyList<Objection>? Objections = null, int? SameAs = null, Talk? Talk = null)
{
	/// <summary>
	/// Whether it may be acted on: it came with a key that is trusted, or somebody has confirmed it. Any other is the word of a stranger, and a program
	/// that reads it only tries it, and says what it found.
	/// </summary>
	public bool IsVouchedFor => Sender is { IsTrusted: true } || Confirmed is not null;

	/// <summary>It once something has been done about it, so that what somebody said isn't waiting for a program any more.</summary>
	/// <param name="by">Who did it, or null if it was a program.</param>
	internal KeptBug DealtWith(string? by) => by is null && Talk is { } talk ? this with { Talk = talk with { Heard = DateTime.UtcNow } } : this;

	/// <summary>
	/// It once something more has been said about it. For one that nobody vouches for, whoever has something done about it confirms it by that, and whoever
	/// turns down all that was suggested closes it, as no program may do either.
	/// </summary>
	/// <returns>Null if there is no room for that, or if something that it answers isn't as it was any more.</returns>
	internal KeptBug? Hear(Message message)
	{
		if ((Talk ?? Talk.None).Say(message) is not { } talk || (Closed is not null && message.Answers is not null))
			return null;
		if (ReferenceEquals(talk, Talk))
			return this;
		var heard = this with { Talk = talk };
		return IsVouchedFor || message.Answers is not { } answers ? heard
			: answers.Any(static answer => answer.Says is Says.Yes or Says.Words) ? heard with { Confirmed = new Confirmation(message.When, message.By) }
			: talk.IsDeclined ? heard with { Closed = new Closing(message.When, message.By, message.Text.Length > 0 ? message.Text : "It stays as it is.") }
			: heard;
	}

	/// <summary>It without the last word, and without what came of that.</summary>
	/// <param name="by">Whose word it has to be.</param>
	/// <returns>Null if somebody has said or suggested something since, or it isn't theirs.</returns>
	internal KeptBug? TakeBack(string id, string? by)
	{
		if (Talk?.TakeBack(id, by) is not { } talk)
			return null;
		var when = Talk.Messages[^1].When;
		return this with { Talk = talk, Confirmed = Confirmed?.When == when ? null : Confirmed, Closed = Closed?.When == when ? null : Closed };
	}
}
