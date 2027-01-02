using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>A suggestion as it was when whoever runs the game last said something to it, so that they only have to read what is new in the one that came of that.</summary>
/// <param name="Version">Which version that was.</param>
/// <param name="Text">What it said.</param>
/// <param name="Pages">What is different since about what its pages would say after a yes. One that is the same isn't here.</param>
/// <param name="IsMore">Whether anything else about it has changed since, such as the other ways or what its pages rest on.</param>
public sealed record Earlier(int Version, DateTime When, string Text, IReadOnlyList<Edit>? Pages = null, bool IsMore = false)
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
				said[page.Name] = (page.Title is null ? said.GetValueOrDefault(page.Name).Title : page.TitleWas, [.. page.Parts.Where(static part => part.Is != Fate.Comes).Select(static part => part with { Is = Fate.Stays })]);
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
		var isMore = was.Title != now.Title || was.Asks != now.Asks || !(was.Others ?? []).SequenceEqual(now.Others ?? []) || !AreSame(was.OtherSettles, now.OtherSettles)
			|| was.Settles?.Why != now.Settles?.Why || was.Settles?.On != now.Settles?.On || was.Settles?.IsSlip != now.Settles?.IsSlip || !RestsOf(was.Settles).SequenceEqual(RestsOf(now.Settles));
		return isAnswered ? new Earlier(was.Version, was.When, was.Text, pages.Count > 0 ? pages : null, isMore) : was.Before! with { Pages = pages.Count > 0 ? pages : null, IsMore = isMore || was.Before!.IsMore };
	}

	// What the pages would rest on from then on, as far as that changes
	private static IEnumerable<string> RestsOf(Settling? settling) => (settling?.Pages ?? []).Where(static page => page.GoesBy is not null).OrderBy(static page => page.Name, StringComparer.Ordinal).Select(static page => $"{page.Name}: {string.Join(' ', page.GoesBy!.Order(StringComparer.Ordinal))}");

	private static bool AreSame(IReadOnlyDictionary<string, Settling>? one, IReadOnlyDictionary<string, Settling>? other) => (one?.Count ?? 0) == (other?.Count ?? 0) && (one is null || one.All(way => other!.GetValueOrDefault(way.Key) is { } its
		&& (way.Value.Why, way.Value.On, way.Value.IsSlip) == (its.Why, its.On, its.IsSlip) && RestsOf(way.Value).SequenceEqual(RestsOf(its)) && TextsOf(way.Value).SequenceEqual(TextsOf(its))));

	private static IEnumerable<string> TextsOf(Settling settling) => Said(settling.Pages).OrderBy(static page => page.Key, StringComparer.Ordinal).Select(static page => $"{page.Key}: {page.Value.Title}\n{string.Concat(page.Value.Parts.Select(static part => part.Text))}");

	private static Dictionary<string, (string? Title, IReadOnlyList<Part> Parts)> Said(IReadOnlyList<Edit>? pages) => (pages ?? []).ToDictionary(static page => page.Name, static page => (page.Title, (IReadOnlyList<Part>)[.. page.Parts.Where(static part => part.Is != Fate.Goes).Select(static part => new Part(Fate.Stays, part.Text))]));
}
