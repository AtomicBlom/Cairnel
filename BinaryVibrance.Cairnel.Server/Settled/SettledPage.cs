using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>What is settled about one subject, as it is now. It is worked out from the decisions, and never written down by itself.</summary>
/// <param name="Name">What it goes by.</param>
/// <param name="Version">The decision that changed it last.</param>
/// <param name="When">When that was made.</param>
/// <param name="Parts">What it says, each sentence with the decision that put it there.</param>
/// <param name="GoesBy">The pages that it rests on.</param>
/// <param name="ToCheck">The decisions that changed one of those since anybody looked whether this still holds.</param>
public sealed partial record SettledPage(string Name, string Title, int Version, DateTime When, IReadOnlyList<Part> Parts, IReadOnlyList<string>? GoesBy = null, IReadOnlyList<int>? ToCheck = null)
{
	/// <summary>All that it says. If that is nothing, it isn't there any more, and only its history is.</summary>
	public string Text => string.Concat(Parts.Select(static part => part.Text));

	/// <summary>Whether a page can be called that. It is the name of a file as well, wherever a copy is made.</summary>
	internal static bool IsName(string? name) => name is not null && Allowed().IsMatch(name);

	/// <summary>Whether a part of a plan can be called that, which has the name of its plan in front, as in <c>the-flood/the-dam</c>.</summary>
	internal static bool IsPart(string? name) => name?.Split('/') is [var plan, var part] && IsName(plan) && IsName(part);

	/// <summary>A page, or none, as it is once a decision has been made.</summary>
	/// <param name="edit">What is different about it, made from the page as it is.</param>
	internal static SettledPage After(SettledPage? page, Edit edit, Decision decision)
	{
		var (parts, gone) = (new List<Part>(), (int?)null);
		foreach (var part in edit.Parts)
		{
			if (part.Is == Fate.Goes)
			{
				gone = part.Decision;
				continue;
			}
			// What only puts a slip of the pen right leaves it to the decision that had it
			parts.Add(part.Is == Fate.Stays ? part : new Part(Fate.Stays, part.Text, (decision.IsSlip ? gone : null) ?? decision.Number));
			gone = part.Is == Fate.Stays ? null : gone;
		}
		return new SettledPage(edit.Name, edit.Title ?? page?.Title ?? edit.Name, decision.Number, decision.When, parts, edit.GoesBy ?? page?.GoesBy);
	}

	// The copy has a README of its own, and the others are no names for files on Windows
	[GeneratedRegex(@"\A(?!(?:readme|con|prn|aux|nul|com[0-9]|lpt[0-9])\z)[a-z0-9][a-z0-9-]{0,79}\z")]
	private static partial Regex Allowed();
}
