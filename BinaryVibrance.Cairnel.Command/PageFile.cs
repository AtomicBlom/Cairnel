namespace BinaryVibrance.Cairnel.Command;

/// <summary>
/// A page of what is settled in a file, for somebody to change and then suggest. Above the text stands what the page goes by, its title, the decision that it
/// was written from, and the pages that it rests on.
/// </summary>
internal sealed record PageFile(string Name, string? Title, int Was, IReadOnlyList<string>? GoesBy, string Text)
{
	private const string Edge = "---";

	public static PageFile Of(SettledPage page) => new(page.Name, page.Title, page.Version, page.GoesBy ?? [], page.Text);

	public static PageFile New(string name) => new(name, "", 0, [], "");

	/// <summary>A word, as long as it can be the name of a page or of a plan.</summary>
	public static string NameOf(string page) => page.Length > 0 && page.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-') ? page
		: throw new Trouble($"{page} is no name for a page or a plan. Those are made of a to z, 0 to 9 and hyphens.");

	/// <summary>Whether a file begins as one of these does.</summary>
	public static bool IsIn(string path) => File.Exists(path) && File.ReadLines(path).FirstOrDefault()?.Trim() == Edge;

	public static PageFile Read(string path)
	{
		if (!File.Exists(path))
			throw new Trouble($"There is no {path}.");
		var lines = File.ReadAllText(path).ReplaceLineEndings("\n").Split('\n');
		var end = lines[0].Trim() == Edge ? Array.FindIndex(lines, 1, static line => line.Trim() == Edge) : -1;
		if (end < 0)
			throw new Trouble($"{path} has to begin as `cairnel page` writes it, with what the page is called between two lines of {Edge}.");
		var head = new Dictionary<string, string>();
		foreach (var line in lines[1..end].Where(static line => !string.IsNullOrWhiteSpace(line)))
		{
			if (line.Split(':', 2, StringSplitOptions.TrimEntries) is not [("page" or "title" or "was" or "goes by") and var word, var value] || !head.TryAdd(word, value))
				throw new Trouble($"{path} says \"{line}\" above its text, and only page, title, was and goes by can stand there, each once.");
		}
		if (head.GetValueOrDefault("page") is not { Length: > 0 } name)
			throw new Trouble($"{path} doesn't say which page it is.");
		if (!int.TryParse(head.GetValueOrDefault("was", "0"), out var was))
			throw new Trouble($"{path} has to have a number behind was, as `cairnel page` writes it.");
		return new PageFile(name, head.GetValueOrDefault("title") is { Length: > 0 } title ? title : null, was, head.GetValueOrDefault("goes by")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), string.Join('\n', lines[(end + 1)..]).Trim());
	}

	public override string ToString() => $"{Edge}\npage: {Name}\ntitle: {Title}\nwas: {Was}\ngoes by: {string.Join(", ", GoesBy ?? [])}\n{Edge}\n{Text}\n";
}
