namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>What somebody sends along with a suggestion, to say what a yes would change in what is settled.</summary>
/// <param name="Why">The reason, if it isn't what the suggestion says.</param>
/// <param name="On">When it was settled already, if it only has to be written down.</param>
/// <param name="IsSlip">Whether it only puts a slip of the pen right, and decides nothing.</param>
internal sealed record Proposal(IReadOnlyList<Proposal.Page> Pages, string? Why = null, DateOnly? On = null, bool IsSlip = false)
{
	private const int MostPages = 10;
	private const int LongestWhy = 20_000;

	public bool IsSound => Pages.Count is > 0 and <= MostPages && Pages.All(static page => page is { IsSound: true }) && Pages.DistinctBy(static page => page.Name).Count() == Pages.Count && Why is not { Length: > LongestWhy };

	public int Length => Pages.Sum(static page => page.Text.Length) + (Why?.Length ?? 0);

	/// <param name="Name">What the page goes by, with its plan in front if it is a part of one.</param>
	/// <param name="Text">All that it would say, in Markdown. Nothing at all takes it away.</param>
	/// <param name="Was">The decision that had changed it last when this was made, or 0 if it is a new page.</param>
	/// <param name="Title">What it is called, or null if that stays.</param>
	/// <param name="GoesBy">The pages that it rests on, or null if that stays. Only a part of a plan rests on another part, as plans come and go.</param>
	public sealed record Page(string Name, string Text, int Was = 0, string? Title = null, IReadOnlyList<string>? GoesBy = null)
	{
		private const int LongestText = 20_000;
		private const int LongestTitle = 200;
		private const int MostGoesBy = 20;

		public bool IsSound => (SettledPage.IsName(Name) || SettledPage.IsPart(Name)) && Text.Length <= LongestText && Was >= 0
			&& (Title is null || (!string.IsNullOrWhiteSpace(Title) && Title.Length <= LongestTitle && !Title.Any(char.IsControl)))
			&& (GoesBy is null || (GoesBy.Count <= MostGoesBy && GoesBy.All(name => SettledPage.IsName(name) || (SettledPage.IsPart(Name) && SettledPage.IsPart(name))) && !GoesBy.Contains(Name)));
	}
}
