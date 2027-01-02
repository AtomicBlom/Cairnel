using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>A suggestion as it was when whoever runs the game last said something to it, so that they only have to read what is new in the one that came of that.</summary>
/// <param name="Version">Which version that was.</param>
/// <param name="Text">What it said.</param>
/// <param name="Pages">What is different since about what its pages would say after a yes. One that is the same isn't here.</param>
public sealed record Earlier(int Version, DateTime When, string Text, IReadOnlyList<Edit>? Pages = null)
{
	internal int Length => Text.Length + (Pages?.Sum(static page => page.Length) ?? 0);

	/// <summary>It without what stays in its pages.</summary>
	internal Earlier Short => this with { Pages = Pages?.Select(static page => page.Short).ToList() };

	/// <param name="was">The suggestion that is being changed.</param>
	/// <param name="now">What it is changed to.</param>
	/// <param name="isAnswered">Whether they have said something to it as it was. What they said something to before that is what they know of it otherwise.</param>
	/// <returns>What they know of it, or null if they have never said anything to it.</returns>
	internal static Earlier? Of(Suggestion was, Suggestion now, bool isAnswered)
	{
		if (!isAnswered && was.Before is null)
			return null;
		var said = Said(was.Settles?.Pages);
		// The pages that were the same as they knew them until now aren't in there, and are as they were a moment ago
		if (!isAnswered && was.Before is { Pages: { } changed })
			foreach (var page in changed)
				said[page.Name] = (page.TitleWas ?? page.Title, [.. page.Parts.Where(static part => part.Is != Fate.Comes).Select(static part => part with { Is = Fate.Stays })]);
		var says = Said(now.Settles?.Pages);
		var pages = new List<Edit>();
		foreach (var name in says.Keys.Union(said.Keys))
		{
			var (before, after) = (said.GetValueOrDefault(name), says.GetValueOrDefault(name));
			var title = after.Title ?? before.Title;
			var edit = new Edit(name, 0, Weaving.Weave(before.Parts ?? [], string.Concat((after.Parts ?? []).Select(static part => part.Text))), title == before.Title ? null : title, TitleWas: before.Title);
			if (edit.IsDifferent)
				pages.Add(edit);
		}
		return new Earlier(isAnswered ? was.Version : was.Before!.Version, isAnswered ? was.When : was.Before!.When, isAnswered ? was.Text : was.Before!.Text, pages.Count > 0 ? pages : null);
	}

	private static Dictionary<string, (string? Title, IReadOnlyList<Part> Parts)> Said(IReadOnlyList<Edit>? pages) => (pages ?? []).ToDictionary(static page => page.Name, static page => (page.Title, (IReadOnlyList<Part>)[.. page.Parts.Where(static part => part.Is != Fate.Goes).Select(static part => new Part(Fate.Stays, part.Text))]));
}
