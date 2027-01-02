using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Plans;

/// <summary>The plans of a game, each in a file. What their parts say is with what is settled, as it is decided in the same way.</summary>
public sealed class PlanStore
{
	/// <summary>The most that can be open for a program to begin another, so that one that goes astray doesn't bury the rest.</summary>
	public const int MostOpen = 50;

	// What is written of them is held in memory, all of it
	private const int Most = 1000;
	// Somebody can always begin one, however many programs have begun
	private const int MostOfPrograms = Most / 2;

	private readonly string _folder;
	private readonly SettledStore _settled;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<string, Plan> _plans = new(StringComparer.Ordinal);

	/// <param name="settled">What their parts say.</param>
	public PlanStore(string folder, SettledStore settled)
	{
		(_folder, _settled) = (folder, settled);
		Directory.CreateDirectory(folder);
		foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
		{
			var plan = Json.Read<Plan>(file);
			_plans[plan.Name] = plan;
		}
	}

	/// <summary>Every plan that there is, by name, with those that are closed.</summary>
	public IReadOnlyList<Plan> All()
	{
		lock (_lock)
			return [.. _plans.Values];
	}

	public Plan? Find(string name)
	{
		lock (_lock)
			return _plans.GetValueOrDefault(name);
	}

	/// <summary>Begin a plan, or have some of what it says be another.</summary>
	/// <param name="by">Who does, or null if it is a program.</param>
	/// <param name="asked">The pages of parts that somebody still has to say yes or no to.</param>
	/// <returns>It as it is now, or why it can't be.</returns>
	internal (Plan? Plan, string? Problem) Change(string name, PlanChange change, string? by, IReadOnlySet<string> asked)
	{
		lock (_lock)
		{
			var plan = Find(name);
			if (change.Was != (plan?.Version ?? 0))
				return (null, plan is null ? $"There is no plan called {name} yet, so it was 0." : "Somebody was faster: the plan isn't as it was when you read it. Look at it again.");
			if (plan is null && (change.Title is null || change.Text is null))
				return (null, $"{name} is a new plan, so it has to have a title and say what it is for.");
			if (plan is null && by is null && _plans.Values.Count(static one => one.Closed is null) >= MostOpen)
				return (null, $"There are {MostOpen} open already. Close those that are done.");
			if (plan is null && _plans.Count >= (by is null ? MostOfPrograms : Most))
				return (null, $"There are {_plans.Count} plans already, with those that are closed. Delete some that nothing was ever agreed about.");
			if (plan is { Closed: not null })
				return (null, "It is closed, and stays as it was. Open it again first.");
			var parts = change.Parts?.Select(static part => part with { Title = part.Title.Trim() }).ToList() ?? plan?.Parts ?? [];
			foreach (var page in (plan?.Parts ?? []).ExceptBy(parts.Select(static part => part.Name), static part => part.Name).Select(part => plan!.PageOf(part)))
			{
				if (asked.Contains(page))
					return (null, $"Somebody still has to say yes or no to {page}. Take that back first.");
				if (_settled.Find(page) is { Parts.Count: > 0 })
					return (null, $"{page} has been agreed, so it only goes by a yes. Suggest that it says nothing any more, and take it out after that.");
			}
			return (Write(new Plan(name, change.Was + 1, change.Title?.Trim() ?? plan!.Title, change.Text?.Trim() ?? plan!.Text, DateTime.UtcNow, parts, by, by is null ? change.As : null)), null);
		}
	}

	/// <summary>Say that there is nothing left to do for a plan.</summary>
	/// <param name="by">Who says so, or null if it is a program, which can't while some of it isn't in the game.</param>
	/// <param name="asked">The pages of parts that somebody still has to say yes or no to.</param>
	/// <returns>It as it is now, or why it can't be closed. Neither if there is none of that name.</returns>
	internal (Plan? Plan, string? Problem) Close(string name, string? by, string why, IReadOnlySet<string> asked)
	{
		lock (_lock)
		{
			if (Find(name) is not { } plan)
				return (null, null);
			if (plan.Closed is not null)
				return (plan, null);
			var pages = plan.Parts.Select(plan.PageOf).ToList();
			return pages.Find(asked.Contains) is { } waiting ? (null, $"Somebody still has to say yes or no to {waiting}.")
				: by is null && pages.Count == 0 ? (null, "Nothing of it has been built, as it has no parts yet, so only somebody who has signed in can say that nothing is left to do for it.")
				: by is null && pages.Find(page => !_settled.IsBuilt(page)) is { } left ? (null, $"{left} isn't in the game yet, so only somebody who has signed in can say that nothing is left to do for it.")
				: (Write(plan with { Version = plan.Version + 1, Closed = new Closing(DateTime.UtcNow, by, why) }), null);
		}
	}

	/// <summary>Have a plan that was closed be open again.</summary>
	/// <returns>It as it is now, or null if there is none of that name.</returns>
	internal Plan? Open(string name)
	{
		lock (_lock)
			return Find(name) is not { } plan ? null : plan.Closed is null ? plan : Write(plan with { Version = plan.Version + 1, Closed = null });
	}

	/// <summary>Let go of a plan. One that something was ever agreed about is never gone.</summary>
	/// <param name="asked">The pages of parts that somebody still has to say yes or no to.</param>
	/// <returns>Whether it is gone, or null if there is none of that name.</returns>
	internal bool? Delete(string name, IReadOnlySet<string> asked)
	{
		lock (_lock)
		{
			if (Find(name) is not { } plan)
				return null;
			if (_settled.HasPartsOf(name) || plan.Parts.Any(part => asked.Contains(plan.PageOf(part))))
				return false;
			File.Delete(PathOf(name));
			return _plans.Remove(name);
		}
	}

	/// <summary>Why nothing can be agreed about some pages, or null if it can. Those that are parts of no plan are left out of this.</summary>
	internal string? Objection(IEnumerable<string> pages)
	{
		foreach (var page in pages.Where(SettledPage.IsPart))
		{
			if (Find(page.Split('/')[0]) is not { } plan)
				return $"There is no plan for {page} to be a part of. Write that first.";
			if (plan.Closed is not null)
				return $"The plan that {page} is a part of is closed. Open it again first.";
			if (!plan.Parts.Any(part => plan.PageOf(part) == page))
				return $"The plan has no part called {page}. Put it in there first, in its place among the others.";
		}
		return null;
	}

	// The disk first, so that nothing looks done that a restart would undo
	private Plan Write(Plan plan)
	{
		Json.Write(PathOf(plan.Name), plan);
		return _plans[plan.Name] = plan;
	}

	private string PathOf(string name) => Path.Combine(_folder, $"{name}.json");
}
