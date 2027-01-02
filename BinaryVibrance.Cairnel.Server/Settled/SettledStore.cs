using System.Collections.Immutable;

namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>
/// What is settled about a game: every decision that was made, each in a file, and the pages that they add up to. The pages are worked out from the
/// decisions, so that the two never say different things.
/// </summary>
public sealed class SettledStore
{
	private readonly string _folder;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<int, Decision> _decisions = [];
	private ImmutableSortedDictionary<string, SettledPage> _pages = ImmutableSortedDictionary.Create<string, SettledPage>(StringComparer.Ordinal);
	// The last decision up to which somebody has looked whether a page still holds
	private Dictionary<string, int> _checked;

	private string Checked => Path.Combine(_folder, "checked.json");

	public SettledStore(string folder)
	{
		_folder = folder;
		Directory.CreateDirectory(folder);
		_checked = File.Exists(Checked) ? Json.Read<Dictionary<string, int>>(Checked) : [];
		foreach (var file in Directory.EnumerateFiles(folder, "decision-*.json"))
		{
			var decision = Json.Read<Decision>(file);
			_decisions.Add(decision.Number, decision);
		}
		WorkOut();
	}

	/// <summary>Every page there is, by name, with those that say nothing any more. What the parts of plans say isn't among them.</summary>
	public IReadOnlyList<SettledPage> Pages()
	{
		lock (_lock)
			return [.. _pages.Values.Where(static page => !SettledPage.IsPart(page.Name)).Select(Marked)];
	}

	public SettledPage? Find(string name)
	{
		lock (_lock)
			return _pages.GetValueOrDefault(name) is { } page ? Marked(page) : null;
	}

	/// <summary>Whether anything was ever decided about a part of a plan.</summary>
	internal bool HasPartsOf(string plan)
	{
		lock (_lock)
			return _pages.Keys.Any(name => name.StartsWith($"{plan}/", StringComparison.Ordinal));
	}

	/// <summary>Whether all that a page says is so in the game now. One that says nothing isn't.</summary>
	/// <remarks>A decision that only took something away left no sentence of its own, and has to be built all the same.</remarks>
	internal bool IsBuilt(string name)
	{
		lock (_lock)
			return _pages.GetValueOrDefault(name) is { Parts.Count: > 0 } page && _decisions.Values.Where(one => one is { Built: null, IsSlip: false } && one.Pages.Any(edit => edit.Name == name))
				.All(one => page.Parts.All(part => part.Decision != one.Number) && _decisions.Values.Any(other => other.Overturns?.Contains(one.Number) is true));
	}

	/// <summary>Every decision that was ever made, oldest first.</summary>
	public IReadOnlyList<Decision> Decisions()
	{
		lock (_lock)
			return [.. _decisions.Values];
	}

	public Decision? Find(int number)
	{
		lock (_lock)
			return _decisions.GetValueOrDefault(number);
	}

	/// <summary>Say that what was decided is so in the game now, or that it isn't after all.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	public Decision? Build(int number, Built? built)
	{
		lock (_lock)
			return _decisions.GetValueOrDefault(number) is { } decision ? Write(decision with { Built = built }) : null;
	}

	/// <summary>Say that a page still holds after the pages that it rests on were changed.</summary>
	/// <param name="until">The last decision that whoever says so knew of.</param>
	/// <returns>It as it is now, or null if there is none of that name.</returns>
	public SettledPage? Check(string name, int until)
	{
		lock (_lock)
		{
			if (!_pages.ContainsKey(name))
				return null;
			if (until > _checked.GetValueOrDefault(name))
			{
				var now = new Dictionary<string, int>(_checked) { [name] = until };
				Json.Write(Checked, now);
				_checked = now;
			}
			return Find(name);
		}
	}

	/// <summary>Work out what is different between the pages and what they would say.</summary>
	/// <returns>That, or why it can't be said yes to.</returns>
	internal (Settling? Settling, string? Problem) Compare(Proposal proposal)
	{
		lock (_lock)
		{
			var edits = new List<Edit>();
			foreach (var (name, text, was, title, goesBy) in proposal.Pages)
			{
				var page = _pages.GetValueOrDefault(name);
				if (was != (page?.Version ?? 0))
					return (null, page is null ? $"There is no page called {name} yet, so it was 0." : $"{name} isn't as it was when you read it: {page.Version} changed it last. Look at it again.");
				if (page is null && title is null)
					return (null, $"{name} is a new page, so it has to have a title.");
				if (goesBy?.FirstOrDefault(other => !_pages.ContainsKey(other) && !proposal.Pages.Any(one => one.Name == other)) is { } missing)
					return (null, $"There is no page called {missing} for {name} to go by.");
				if (Weaving.SentencesOf(text).Count > Weaving.MostSentences)
					return (null, $"{name} would have more than {Weaving.MostSentences} sentences. Make several pages of it.");
				var (isCalled, rests) = (title == page?.Title ? null : title, goesBy is null || Edit.AreSame(goesBy, page?.GoesBy) ? null : goesBy);
				var edit = new Edit(name, was, Weaving.Weave(page?.Parts ?? [], text), isCalled, rests, isCalled is null ? null : page?.Title, rests is null ? null : page?.GoesBy);
				if (!edit.IsDifferent)
					return (null, $"{name} says that already.");
				edits.Add(edit);
			}
			return (new Settling(edits, proposal.Why, proposal.On, proposal.IsSlip), null);
		}
	}

	/// <summary>Why some changes can't be made any more, one after the other, or null if they can.</summary>
	internal string? Objection(IEnumerable<Settling> settlings)
	{
		lock (_lock)
		{
			var (pages, number) = (_pages, int.MaxValue);
			foreach (var settling in settlings)
			{
				foreach (var edit in settling.Pages)
				{
					if (Fit(pages.GetValueOrDefault(edit.Name), edit) is not { } fitting)
						return $"{pages.GetValueOrDefault(edit.Name)?.Title ?? edit.Name} has been changed since, in the same place. It has to be suggested again, from what it says now.";
					pages = pages.SetItem(edit.Name, SettledPage.After(pages.GetValueOrDefault(edit.Name), fitting, new Decision(number, default, "", "", [], 0, 0, "")));
				}
			}
			return null;
		}
	}

	/// <summary>Make a decision. <see cref="Objection"/> has to have been asked first whether it can be made.</summary>
	/// <param name="decision">All that there is to say of it but what it changes and overturns.</param>
	internal Decision Decide(Decision decision, Settling settling)
	{
		lock (_lock)
		{
			var edits = settling.Pages.Select(edit => Fit(_pages.GetValueOrDefault(edit.Name), edit) ?? throw new InvalidOperationException($"{edit.Name} has been changed in the same place.")).ToList();
			var gone = settling.IsSlip ? [] : edits.SelectMany(static edit => edit.Parts).Where(static part => part.Is == Fate.Goes).Select(static part => part.Decision).OfType<int>().Distinct().Order().ToList();
			var made = Write(decision with { Pages = edits, On = settling.On, IsSlip = settling.IsSlip, Overturns = gone.Count > 0 ? gone : null });
			_pages = With(_pages, made);
			return made;
		}
	}

	/// <summary>Whether some decisions can be taken back together, as if they had never been made: nothing has been built or decided on top of them.</summary>
	internal bool IsLast(IReadOnlyList<int> numbers)
	{
		lock (_lock)
		{
			var theirs = numbers.Select(number => _decisions.GetValueOrDefault(number)).OfType<Decision>().ToList();
			var names = theirs.SelectMany(static one => one.Pages).Select(static edit => edit.Name).ToHashSet();
			return theirs.TrueForAll(static one => one.Built is null) && _decisions.Values.All(one => numbers.Contains(one.Number) || one.Number < theirs.Select(static its => its.Number).DefaultIfEmpty(0).Min() || !one.Pages.Any(edit => names.Contains(edit.Name)));
		}
	}

	/// <summary>Forget some decisions, as if they had never been made.</summary>
	internal void Forget(IReadOnlyList<int> numbers)
	{
		if (numbers.Count == 0)
			return;
		lock (_lock)
		{
			foreach (var number in numbers)
				_decisions.Remove(number);
			WorkOut();
			foreach (var number in numbers)
			{
				try
				{
					File.Delete(PathOf(number));
				}
				catch (Exception e) when (e is IOException or UnauthorizedAccessException)
				{
					// No question has what said so, so it is forgotten again at the next start
				}
			}
		}
	}

	// A change that was made from an earlier page is made to the one that there is, if it is about something else than what was changed since. What was to
	// begin a page doesn't go with what has begun it since, and what was to be added to one is no page without it
	private static Edit? Fit(SettledPage? page, Edit edit)
	{
		if (edit.Was == (page?.Version ?? 0))
			return edit;
		if (page is not { Parts.Count: > 0 } || edit.Parts.All(static part => part.Is == Fate.Comes) || !edit.IsStillAbout(page))
			return null;
		return Weaving.Merge(edit.Parts, [.. page.Parts.Select(static part => part.Text)]) is { } text ? edit with { Was = page.Version, Parts = Weaving.Weave(page.Parts, text) } : null;
	}

	private static ImmutableSortedDictionary<string, SettledPage> With(ImmutableSortedDictionary<string, SettledPage> pages, Decision decision) =>
		decision.Pages.Aggregate(pages, (all, edit) => all.SetItem(edit.Name, SettledPage.After(all.GetValueOrDefault(edit.Name), edit, decision)));

	private void WorkOut() => _pages = _decisions.Values.Aggregate(_pages.Clear(), With);

	// What was changed after the page itself, and that nobody has looked at since
	private SettledPage Marked(SettledPage page)
	{
		if (page.GoesBy is not { Count: > 0 } others || page.Parts.Count == 0)
			return page;
		var since = Math.Max(page.Version, _checked.GetValueOrDefault(page.Name));
		var changed = _decisions.Values.Where(one => one.Number > since && !one.IsSlip && one.Pages.Any(edit => others.Contains(edit.Name))).Select(static one => one.Number).ToList();
		return changed.Count > 0 ? page with { ToCheck = changed } : page;
	}

	// The disk first, so that nothing looks decided that a restart would undo
	private Decision Write(Decision decision)
	{
		Json.Write(PathOf(decision.Number), decision);
		return _decisions[decision.Number] = decision;
	}

	private string PathOf(int number) => Path.Combine(_folder, $"decision-{number}.json");
}
