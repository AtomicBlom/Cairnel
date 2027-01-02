using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Plans;

/// <summary>How a plan is sent out: with what each of its parts says, and how far that is.</summary>
internal sealed record SeenPlan(string Name, int Version, string Title, string Text, DateTime When, IReadOnlyList<SeenPlan.Part> Parts, string? By, string? As, Closing? Closed)
{
	/// <param name="questions">What is being asked, from <see cref="Questions.QuestionStore.Asking"/>, which is the same for all plans.</param>
	public static SeenPlan Of(Plan plan, Game game, ILookup<string, (int Question, bool IsSuggested)> questions) => new(plan.Name, plan.Version, plan.Title, plan.Text, plan.When, [.. plan.Parts.Select(part =>
	{
		var (name, page) = (plan.PageOf(part), game.Settled.Find(plan.PageOf(part)));
		var about = questions[name].ToList();
		var step = about.Exists(static one => one.IsSuggested) ? Step.Asked : page is not { Parts.Count: > 0 } ? Step.ToWrite : game.Settled.IsBuilt(name) ? Step.Built : Step.Agreed;
		return new Part(name, page?.Title ?? part.Title, step, page, about.Count > 0 ? [.. about.Select(static one => one.Question).Distinct()] : null);
	})], plan.By, plan.As, plan.Closed);

	/// <param name="Name">What its page goes by, with the plan in front.</param>
	/// <param name="Page">What was agreed about it, if anything ever was.</param>
	/// <param name="Questions">The open questions that are about it.</param>
	internal sealed record Part(string Name, string Title, Step Step, SettledPage? Page, IReadOnlyList<int>? Questions);

	/// <summary>How far a part of a plan is.</summary>
	internal enum Step
	{
		/// <summary>Nothing has been agreed about it, and nobody has been asked.</summary>
		ToWrite,

		/// <summary>Somebody has to say yes or no to what it would say, which may be a change to what was agreed.</summary>
		Asked,

		/// <summary>There was a yes to it, and some of it isn't in the game yet.</summary>
		Agreed,

		/// <summary>All of it is in the game.</summary>
		Built,
	}
}
