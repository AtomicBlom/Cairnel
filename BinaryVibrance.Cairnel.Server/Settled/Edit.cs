namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>What is different about one page.</summary>
/// <param name="Name">What the page goes by.</param>
/// <param name="Was">The decision that changed it last before this was made, or 0 if none had.</param>
/// <param name="Parts">Everything that it said then and would say now, in that order.</param>
/// <param name="Title">What it is called from then on, or null if that stays.</param>
/// <param name="GoesBy">The pages that it rests on from then on, or null if that stays.</param>
public sealed record Edit(string Name, int Was, IReadOnlyList<Part> Parts, string? Title = null, IReadOnlyList<string>? GoesBy = null)
{
	/// <summary>It without what stays, of which only an empty part is left wherever some of that was.</summary>
	internal Edit Short => this with { Parts = [.. Parts.Select(static part => part.Is == Fate.Stays ? new Part(Fate.Stays, "") : part).Where((part, at) => part.Is != Fate.Stays || at == 0 || Parts[at - 1].Is != Fate.Stays)] };

	internal bool IsDifferent => Title is not null || GoesBy is not null || Parts.Any(static part => part.Is != Fate.Stays);

	internal int Length => Parts.Sum(static part => part.Text.Length) + (Title?.Length ?? 0) + (GoesBy?.Sum(static name => name.Length) ?? 0);
}
