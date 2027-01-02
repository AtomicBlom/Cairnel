namespace BinaryVibrance.Cairnel.Command;

/// <summary>A group in a file, for somebody to write in. Above its text stands which one it is, and the version that was changed.</summary>
internal sealed record GroupFile(string Name, int Was, string Text)
{
	private const string Edge = "---";

	public static GroupFile Read(string path)
	{
		if (!File.Exists(path))
			throw new Trouble($"There is no {path}.");
		return File.ReadAllText(path).ReplaceLineEndings("\n").Split('\n', 5) is [Edge, var group, var was, Edge, var text] && group.StartsWith("group: ", StringComparison.Ordinal) && was.StartsWith("was: ", StringComparison.Ordinal) && int.TryParse(was["was: ".Length..], out var version)
			? new GroupFile(group["group: ".Length..].Trim(), version, $"{text.Trim()}\n")
			: throw new Trouble($"{path} has to begin as `cairnel group` writes it, with the group and its version between two lines of {Edge}.");
	}

	public override string ToString() => $"{Edge}\ngroup: {Name}\nwas: {Was}\n{Edge}\n{Text}";
}
