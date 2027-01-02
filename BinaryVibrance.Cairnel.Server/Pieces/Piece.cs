using System.Globalization;
using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Groups;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>A group as a piece of work: what it builds, what it comes after, what it needs, and who is on it, all as its text says.</summary>
internal sealed partial class Piece
{
	private const string Form = "yyyy-MM-dd HH:mm:ss'Z'";

	// What belongs with it often comes right after it was made ready
	private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

	public Piece(SharedGroup group)
	{
		Group = group;
		var line = StateLine().Match(group.Text);
		State = line.Groups["state"].Value.Trim();
		var head = line.Success ? HeadOf(group.Text.ReplaceLineEndings("\n"), line.Value.Trim()) : [];
		(Parts, After) = (Words(head, "Parts"), Words(head, "After"));
		(Needs, Alone) = ([.. Names(head, "Needs").Select(static one => one.ToLowerInvariant())], Names(head, "Alone"));
		if (TakenBy().Match(State) is { Success: true } taken)
			(Folder, Computer) = (taken.Groups["folder"].Value.Trim(), taken.Groups["computer"].Value.Trim());
	}

	public SharedGroup Group { get; }

	public string Name => Group.Name;

	/// <summary>How far it is, in the words of whoever wrote that.</summary>
	public string State { get; }

	/// <summary>The parts of plans that it builds.</summary>
	public IReadOnlyList<string> Parts { get; }

	/// <summary>What has to be in, or settled, before it is begun: other pieces by their names, and questions by their numbers.</summary>
	public IReadOnlyList<string> After { get; }

	/// <summary>What the computer has to have that it is built on.</summary>
	public IReadOnlyList<string> Needs { get; }

	/// <summary>What nobody else may change while it is being built.</summary>
	public IReadOnlyList<string> Alone { get; }

	/// <summary>The folder that it is being built in, if it says so.</summary>
	public string? Folder { get; }

	public string? Computer { get; }

	/// <summary>Who builds it, as they call themselves in the log.</summary>
	public string? Builder => Folder is null ? null : $"{Folder} on {Computer}";

	public bool IsReady => Is("ready");

	public bool IsTaken => Group.Closed is null && Is("taken");

	/// <summary>Whether what comes after it can begin. That somebody has looked at it as well isn't needed for that.</summary>
	public bool IsIn => Group.Closed is not null || Is("fixed");

	/// <summary>When somebody began on it, which was long ago if nobody wrote that down.</summary>
	public DateTime TakenAt => Group.Steps?.LastOrDefault(static step => WordOf(step.State) == "taken")?.When ?? Group.When ?? DateTime.MinValue;

	/// <summary>When it can be taken, if it was only just made ready.</summary>
	public DateTime? WaitsUntil => ReadySince is { } since && since + Grace > DateTime.UtcNow ? since + Grace : null;

	/// <summary>Those that come first are the lowest: what is urgent, what was sent back, and then the oldest.</summary>
	public DateTime Age => IsUrgent ? DateTime.MinValue : ReadySince ?? DateTime.MinValue.AddTicks(1);

	public bool IsUrgent => State.Equals("ready now", StringComparison.OrdinalIgnoreCase);

	private DateTime? ReadySince => SinceWhen().Match(State) is { Success: true } since
		&& DateTime.TryParseExact(since.Groups["when"].Value, Form, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var when) ? when : null;

	public bool Is(string word) => WordOf(State) == word;

	/// <summary>Whether only half of a report is meant, so that the rest of that can wait for something else.</summary>
	public bool IsHalfOf(int report) => Group.Text.Contains($"**{report}** (only half of it)", StringComparison.Ordinal);

	/// <summary>Whether any of the lines that say what it waits for are different from another's.</summary>
	public bool SaysSomethingElse(Piece? other) => other is null || !Parts.SequenceEqual(other.Parts) || !After.SequenceEqual(other.After) || !Needs.SequenceEqual(other.Needs) || !Alone.SequenceEqual(other.Alone);

	/// <summary>What its text would be once somebody has begun on it.</summary>
	public string TakenText(string folder, string computer) => StateLine().Replace(Group.Text, $"State: taken by {folder.Replace("$", "$$")} on {computer}, {DateTime.UtcNow.ToString(Form, CultureInfo.InvariantCulture)}", 1);

	/// <summary>The first word of how far something is.</summary>
	public static string WordOf(string state) => state.Split([' ', ','], 2, StringSplitOptions.RemoveEmptyEntries) is [var word, ..] ? word.ToLowerInvariant() : "";

	// Only the lines that stand together with how far it is. Further down, somebody may have begun a sentence with the same word
	private static IReadOnlyList<string> HeadOf(string text, string state)
	{
		var lines = text.Split('\n');
		var at = Array.FindIndex(lines, line => line.Trim() == state);
		if (at < 0)
			return [];
		var (from, to) = (at, at);
		while (from > 0 && IsPart(lines[from - 1]))
			from--;
		while (to + 1 < lines.Length && IsPart(lines[to + 1]))
			to++;
		return lines[from..(to + 1)];

		static bool IsPart(string line) => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('#');
	}

	private static IReadOnlyList<string> Words(IReadOnlyList<string> head, string name) => Listed(head, name, [',', ' ', '\t']);

	// Files can have spaces in their names
	private static IReadOnlyList<string> Names(IReadOnlyList<string> head, string name) => Listed(head, name, [',']);

	private static IReadOnlyList<string> Listed(IReadOnlyList<string> head, string name, char[] between) =>
		[.. head.Where(line => line.StartsWith($"{name}:", StringComparison.OrdinalIgnoreCase)).Take(1).SelectMany(line => line[(name.Length + 1)..].Split(between, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)).Distinct(StringComparer.OrdinalIgnoreCase)];

	[GeneratedRegex(@"^State:[ \t]*(?<state>[^\r\n]*)", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex StateLine();

	[GeneratedRegex(@"\Ataken by (?<folder>.+) on (?<computer>[^\s,]+)(?:,|\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex TakenBy();

	[GeneratedRegex(@"\Aready since (?<when>.+)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex SinceWhen();
}
