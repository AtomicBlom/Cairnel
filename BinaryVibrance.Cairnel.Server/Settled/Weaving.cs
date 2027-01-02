using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>Finds out what is different between two texts, a sentence at a time, and has two changes to one text go together.</summary>
internal static partial class Weaving
{
	/// <summary>The most sentences that a page can have, as the time that it takes goes with the square of that.</summary>
	public const int MostSentences = 1000;

	/// <summary>The sentences of a text, each with what stands between it and the next. A line by itself is one as well.</summary>
	public static IReadOnlyList<string> SentencesOf(string text) => [.. Sentence().Matches(Blank().Replace(text.ReplaceLineEndings("\n"), "").Trim()).Select(static match => match.Value).Where(static sentence => sentence.Length > 0)];

	/// <summary>What becomes of each sentence if a page is to say something else. What goes is before what comes in its place.</summary>
	public static IReadOnlyList<Part> Weave(IReadOnlyList<Part> was, string text)
	{
		var now = SentencesOf(text);
		var (at, parts, next) = (Align([.. was.Select(static part => part.Text)], now), new List<Part>(), 0);
		foreach (var (part, its) in was.Zip(at))
		{
			if (its is not { } there)
			{
				parts.Add(part with { Is = Fate.Goes });
				continue;
			}
			while (next < there)
				parts.Add(new Part(Fate.Comes, now[next++]));
			// What stands between two sentences is as it is now
			parts.Add(part with { Is = Fate.Stays, Text = now[next++] });
		}
		return [.. parts, .. now.Skip(next).Select(static sentence => new Part(Fate.Comes, sentence))];
	}

	/// <summary>Make a change to a page that was made from an earlier one.</summary>
	/// <param name="edit">All that the earlier one said, and what becomes of it.</param>
	/// <param name="now">What the page says now.</param>
	/// <returns>What it says with both changes, or null if they are about the same words.</returns>
	public static string? Merge(IReadOnlyList<Part> edit, IReadOnlyList<string> now)
	{
		var before = edit.Where(static part => part.Is != Fate.Comes).ToList();
		var (at, made) = (Align([.. before.Select(static part => part.Text)], now), new List<string>(now));
		// From the end, so that what was found stays where it was
		for (var (i, end) = (edit.Count - 1, before.Count); i >= 0;)
		{
			if (edit[i].Is == Fate.Stays)
			{
				(i, end) = (i - 1, end - 1);
				continue;
			}
			var (to, start) = (i, end);
			for (; i >= 0 && edit[i].Is != Fate.Stays; i--)
				start -= edit[i].Is == Fate.Goes ? 1 : 0;
			var comes = edit.Take((i + 1)..(to + 1)).Where(static part => part.Is == Fate.Comes).Select(static part => part.Text).ToList();
			if (PlaceOf(start, end) is not { } place)
				return null;
			made.RemoveRange(place, end - start);
			made.InsertRange(place, comes);
			// It says itself what stands before it, whichever sentence that is by now
			if (i >= 0 && place > 0)
				made[place - 1] = $"{made[place - 1].TrimEnd()}{edit[i].Text.AsSpan(edit[i].Text.TrimEnd().Length)}";
			end = start;
		}
		return Join(made);

		// Where some of what was there is now, as long as all of it is, and nothing has come in between
		int? PlaceOf(int start, int end) => start < end
			? at[start] is { } first && Enumerable.Range(start, end - start).All(i => at[i] == first + i - start) ? first : null
			: end == before.Count ? now.Count : at[end] ?? (start > 0 ? at[start - 1] + 1 : null);
	}

	/// <summary>Where each sentence of one text is in another, or null where it isn't. What stands between them makes no difference.</summary>
	private static int?[] Align(IReadOnlyList<string> was, IReadOnlyList<string> now)
	{
		var (from, to) = (was.Select(static text => text.Trim()).ToList(), now.Select(static text => text.Trim()).ToList());
		// How many the two have in common from each place on
		var most = new int[from.Count + 1, to.Count + 1];
		for (var i = from.Count - 1; i >= 0; i--)
			for (var j = to.Count - 1; j >= 0; j--)
				most[i, j] = from[i] == to[j] ? most[i + 1, j + 1] + 1 : Math.Max(most[i + 1, j], most[i, j + 1]);
		var at = new int?[from.Count];
		for (var (i, j) = (0, 0); i < from.Count && j < to.Count;)
		{
			if (from[i] == to[j])
				at[i++] = j++;
			else if (most[i + 1, j] >= most[i, j + 1])
				i++;
			else
				j++;
		}
		return at;
	}

	// The last of a text has nothing after it, and may not be the last any more
	private static string Join(List<string> sentences) => string.Concat(sentences.Select((sentence, i) => i < sentences.Count - 1 && !char.IsWhiteSpace(sentence[^1]) ? $"{sentence}\n" : sentence)).TrimEnd();

	// A number at the start of a line is of a list, and no sentence. What is said of a picture belongs to it, however many sentences that is
	[GeneratedRegex("""\G(?:(?>!\[[^\[\]\n]*\]\([^()\s]*\))|[^\n])*?(?:(?<!(?:^|\n)[ \t]*[0-9]{1,9})[.!?…]["'”’)*_\]]*[ \t]+(?=\S)|\n+|\z)""", RegexOptions.CultureInvariant)]
	private static partial Regex Sentence();

	// A line of nothing but spaces looks empty, and would be a sentence that says nothing
	[GeneratedRegex(@"^[^\S\n]+$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
	private static partial Regex Blank();
}
