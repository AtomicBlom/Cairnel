using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Server.Plans;

/// <summary>
/// Something that is too big to be agreed at once, with what it is for, and its parts in order. What each part says is a page, of the same kind as what
/// is settled, and only ever changed by a yes.
/// </summary>
/// <param name="Version">Counts how often it was changed, so that two don't undo what the other does.</param>
/// <param name="Text">What it is for, in Markdown.</param>
/// <param name="By">Who wrote it last, or null if it was a program.</param>
/// <param name="As">What that calls itself.</param>
/// <param name="Closed">That there is nothing left to do for it, if that is so.</param>
public sealed record Plan(string Name, int Version, string Title, string Text, DateTime When, IReadOnlyList<Plan.Part> Parts, string? By = null, string? As = null, Closing? Closed = null)
{
	/// <summary>What the page of one of its parts goes by.</summary>
	internal string PageOf(Part part) => $"{Name}/{part.Name}";

	/// <param name="Title">What it is called until somebody has said yes to it, which says what it is called from then on.</param>
	public sealed record Part(string Name, string Title);
}
