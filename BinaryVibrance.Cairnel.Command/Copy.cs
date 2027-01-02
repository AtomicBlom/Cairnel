using System.Text;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>
/// What is settled, as files for the game's own repository: what is so now, and below that every decision that led there, with what it took away and why. What
/// is the same on the server is always the same here, so that only what was decided makes a difference to the repository.
/// </summary>
internal static class Copy
{
	private const string Made = "<!-- Made by `cairnel copy`, so don't change it here. Ask a question about it instead, and it changes with the answer. -->";

	/// <param name="pages">Those to write, or null for all of them.</param>
	/// <param name="isOnlyChecked">Whether nothing is written, and it is only said what would be.</param>
	/// <returns>The files that are different, by name.</returns>
	public static async Task<IReadOnlyList<string>> Write(Server server, string folder, IReadOnlyList<string>? pages, bool isOnlyChecked)
	{
		var (all, decisions, questions) = (await server.Get<List<SettledPage>>("settled"), await server.Get<List<Decision>>("decisions"), await server.Get<List<Question>>("questions"));
		if (pages?.FirstOrDefault(name => all.TrueForAll(page => page.Name != name)) is { } missing)
			throw new Trouble($"Nothing is settled under {missing}.");
		if (all.Find(static page => !page.Name.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-')) is not null)
			throw new Trouble("The server has a page whose name is no name for a file. Nothing was written.");
		var files = all.Where(page => pages?.Contains(page.Name) is not false).ToDictionary(static page => $"{page.Name}.md", page => TextOf(page, all, decisions, questions));
		// A list of some would leave the others out of it, or name what isn't there
		if (pages is null)
			files.Add("README.md", ListOf(all));
		var different = files.Where(file => Path.Combine(folder, file.Key) is var path && !(File.Exists(path) && Same(File.ReadAllText(path), file.Value))).Select(static file => file.Key).ToList();
		// Somebody took back what made them. Anything else in there isn't ours
		var gone = pages is null && Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*.md").Where(path => !files.ContainsKey(Path.GetFileName(path)) && File.ReadAllText(path).StartsWith(Made, StringComparison.Ordinal)).ToList() : [];
		if (!isOnlyChecked)
		{
			if (different.FirstOrDefault(name => Path.Combine(folder, name) is var path && File.Exists(path) && !File.ReadAllText(path).StartsWith(Made, StringComparison.Ordinal)) is { } theirs)
				throw new Trouble($"{Path.Combine(folder, theirs)} is there already, and somebody wrote it by hand. Nothing was written.");
			Directory.CreateDirectory(folder);
			foreach (var name in different)
				await File.WriteAllTextAsync(Path.Combine(folder, name), files[name]);
			gone.ForEach(File.Delete);
		}
		return [.. different.Concat(gone.Select(static path => Path.GetFileName(path)!)).Order(StringComparer.Ordinal)];
	}

	// Git may have given it the ends of lines that this computer has
	private static bool Same(string one, string other) => one.ReplaceLineEndings("\n") == other;

	private static string ListOf(List<SettledPage> all)
	{
		var text = new StringBuilder($"{Made}\n# What is settled\n\nWhat is so now, a page for each thing that it is about, and below each how it came to that.\n\n");
		foreach (var page in all.Where(static page => page.Text.Length > 0).OrderBy(static page => page.Title, StringComparer.Ordinal))
			text.Append($"- [{page.Title}]({page.Name}.md)\n");
		return text.ToString();
	}

	private static string TextOf(SettledPage page, List<SettledPage> all, List<Decision> decisions, List<Question> questions)
	{
		var text = new StringBuilder($"{Made}\n# {page.Title}\n\n{(page.Text.Length > 0 ? page.Text : "It says nothing any more.")}\n\n");
		if (page.GoesBy is { Count: > 0 } others)
			text.Append($"It rests on {string.Join(", ", others.Select(name => $"[{all.Find(other => other.Name == name)?.Title ?? name}]({name}.md)"))}.\n\n");
		text.Append("---\n\n## How it came to this\n");
		foreach (var decision in decisions.Where(one => one.Pages.Any(edit => edit.Name == page.Name)).Reverse())
		{
			text.Append($"\n### {decision.Number}: {decision.Title}\n\n{Telling.Day(decision.Day)}, for the question: {questions.Find(one => one.Number == decision.Question)?.Title}\n\n{decision.Why.ReplaceLineEndings("\n").Trim()}\n");
			if (decision.Said is { } said)
				text.Append($"\n> {said.ReplaceLineEndings("\n").Trim().Replace("\n", "\n> ")}\n");
			var parts = decision.Pages.First(edit => edit.Name == page.Name).Parts;
			Add("Gone", Fate.Goes, part => part.Decision is { } from && !decision.IsSlip ? $" ({from}: {decisions.Find(one => one.Number == from)?.Title})" : "");
			// All of a page that is new is above, or has gone since, which its own decision says
			if (parts.Any(static part => part.Is != Fate.Comes))
				Add("New", Fate.Comes, static _ => "");

			void Add(string what, Fate fate, Func<Part, string> more)
			{
				var some = parts.Where(part => part.Is == fate).ToList();
				if (some.Count > 0)
					text.Append($"\n{what}:\n\n{string.Concat(some.Select(part => $"- {Telling.Line(part.Text)}{more(part)}\n"))}");
			}
		}
		return Pictures.Named(text.ToString());
	}
}
