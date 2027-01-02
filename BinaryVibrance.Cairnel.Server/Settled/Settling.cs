namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>What a yes to a suggestion would change in what is settled.</summary>
/// <param name="Why">The reason, or null if that is what the suggestion says.</param>
/// <param name="On">When it was settled already, if it only has to be written down.</param>
/// <param name="IsSlip">Whether it only puts a slip of the pen right, and decides nothing.</param>
public sealed record Settling(IReadOnlyList<Edit> Pages, string? Why = null, DateOnly? On = null, bool IsSlip = false)
{
	/// <summary>It without what stays in its pages.</summary>
	internal Settling Short => this with { Pages = [.. Pages.Select(static page => page.Short)] };

	internal int Length => Pages.Sum(static page => page.Length) + (Why?.Length ?? 0);
}
