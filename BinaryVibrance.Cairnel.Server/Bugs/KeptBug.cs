using BinaryVibrance.Cairnel.Server.Keys;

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
public sealed record KeptBug(int Number, DateTime Came, Bug Bug, IReadOnlyList<BugFile> Files, Sender? Sender = null, Confirmation? Confirmed = null, IReadOnlyList<Evidence>? Evidence = null, Sorting? Sorting = null, Closing? Closed = null, IReadOnlyList<Objection>? Objections = null, int? SameAs = null)
{
	/// <summary>
	/// Whether it may be acted on: it came with a key that is trusted, or somebody has confirmed it. Any other is the word of a stranger, and a program
	/// that reads it only tries it, and says what it found.
	/// </summary>
	public bool IsVouchedFor => Sender is { IsTrusted: true } || Confirmed is not null;
}
