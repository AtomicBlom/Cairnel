using BinaryVibrance.Cairnel.Server.Settled;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Plans;

/// <summary>What somebody says of a plan. Whatever they leave out stays as it is.</summary>
/// <param name="Was">The version that it was made from, or 0 for a new one.</param>
/// <param name="Parts">All of its parts, in order.</param>
/// <param name="As">What a program calls itself that writes it.</param>
internal sealed record PlanChange(int Was = 0, string? Title = null, string? Text = null, IReadOnlyList<Plan.Part>? Parts = null, string? As = null)
{
	private const int LongestTitle = 200;
	private const int LongestText = 20_000;
	private const int MostParts = 60;

	public bool IsSound => (Title is null || IsTitle(Title)) && (Text is null || (!string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText)) && Saying.IsName(As)
		&& (Parts is null || (Parts.Count <= MostParts && Parts.All(static part => part is not null && SettledPage.IsName(part.Name) && part.Title is not null && IsTitle(part.Title)) && Parts.DistinctBy(static part => part.Name).Count() == Parts.Count));

	private static bool IsTitle(string title) => !string.IsNullOrWhiteSpace(title) && title.Length <= LongestTitle && !title.Any(char.IsControl);
}
