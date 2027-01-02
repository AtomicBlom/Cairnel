using System.Globalization;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>
/// The text of a group: how far it is, which reports are in it, and below that what whoever fixes them has to know. It is all that the server holds of a
/// group but for what was said about it.
/// </summary>
internal static partial class GroupText
{
	public const string Wrong = "What is wrong";
	public const string Check = "How to check it";
	public const string ToDo = "What to do";

	public const string Gathering = "gathering";

	/// <summary>It can be taken at once.</summary>
	public const string Ready = "ready";

	/// <summary>It can be taken at once, and goes before the others.</summary>
	public const string ReadyNow = "ready now";

	private const string Reported = "What was reported";
	private const string Done = "What was done";
	private const string SentBack = "**Sent back:**";
	private const string ReadySince = "ready since ";
	private const string Form = "yyyy-MM-dd HH:mm:ss'Z'";

	// What belongs with it often comes right after
	private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

	/// <param name="isPlanned">Whether it only builds what was planned, and nobody has reported anything.</param>
	public static string New(string name, bool isPlanned) => $"# {name}\n\nState: {Gathering}\nReports: \n\n{(isPlanned ? "" : $"## {Reported}\n\n## {Wrong}\n\n")}## {ToDo}\n\n## {Check}\n\n## {Done}\n";

	public static string StateOf(string text) => StateLine().Match(text).Groups["state"].Value.Trim();

	/// <summary>Whether it is that far, by the first word of its state.</summary>
	public static bool Is(string text, string state) => StateOf(text).Split(' ')[0].Equals(state, StringComparison.OrdinalIgnoreCase);

	public static string WithState(string text, string state) => WithLine(text, StateLine(), $"State: {state}");

	public static IReadOnlyList<int> ReportsOf(string text) => [.. Number().Matches(ReportsLine().Match(text).Value).Select(static number => int.Parse(number.ValueSpan, CultureInfo.InvariantCulture)).Distinct()];

	/// <summary>It with more reports in it.</summary>
	/// <param name="added">Each with what it says, as an item of a list.</param>
	public static string With(string text, IReadOnlyList<(int Number, string Item)> added)
	{
		var with = WithLine(text, ReportsLine(), $"Reports: {string.Join(", ", ReportsOf(text).Concat(added.Select(static one => one.Number)))}");
		var items = string.Concat(added.Select(static one => $"{one.Item}\n"));
		if (added.Count == 0)
			return with;
		// It was begun for something that was planned, and has more to it now
		if (!with.Contains($"\n## {Wrong}", StringComparison.Ordinal) && with.IndexOf($"\n## {ToDo}", StringComparison.Ordinal) is var todo and >= 0)
			with = with.Insert(todo, $"\n## {Reported}\n\n## {Wrong}\n");
		var at = with.IndexOf($"\n## {Wrong}", StringComparison.Ordinal);
		return at < 0 ? $"{with.TrimEnd()}\n\n{items}" : with.Insert(at, items);
	}

	/// <summary>The parts of plans that it builds.</summary>
	public static IReadOnlyList<string> PartsOf(string text) => NamesIn(text, "Parts", [',', ' ', '\t']);

	/// <summary>What only whoever builds it may change.</summary>
	public static IReadOnlyList<string> AloneOf(string text) => NamesIn(text, "Alone", [',']);

	/// <summary>It with one of the lines that stand with how far it is, and that say what it builds or waits for.</summary>
	/// <param name="values">What that says then. If that is nothing, there is no such line.</param>
	public static string WithNames(string text, string line, IReadOnlyList<string> values)
	{
		var lines = text.Split('\n').ToList();
		var (from, to) = HeadOf(lines);
		if (from < 0)
			return WithNames(WithState(text, Gathering), line, values);
		var at = lines.FindIndex(from, to - from, one => IsFor(one, line));
		if (at >= 0)
			lines.RemoveAt(at);
		if (values.Count > 0)
			lines.Insert(at >= 0 ? at : to, $"{line}: {string.Join(", ", values)}");
		return string.Join('\n', lines);
	}

	/// <summary>What somebody wrote of it in a file, with how far it is and the reports in it as they are, as those aren't for a file to say.</summary>
	public static string Rewritten(string text, string was) => WithLine(WithLine(text, ReportsLine(), ReportsLine().Match(was).Value.TrimEnd()), StateLine(), StateLine().Match(was).Value.TrimEnd());

	/// <summary>What stands below a heading.</summary>
	public static string Part(string text, string heading)
	{
		var lines = text.Split('\n');
		var at = Array.FindIndex(lines, line => line.Trim() == $"## {heading}");
		return at < 0 ? "" : string.Join('\n', lines.Skip(at + 1).TakeWhile(static line => !line.StartsWith("## ", StringComparison.Ordinal))).Trim();
	}

	/// <summary>It with something more at its end, which is where it says what was done.</summary>
	public static string AndThen(string text, string more) => $"{(text.Contains($"## {Done}", StringComparison.Ordinal) ? text : $"{text.TrimEnd()}\n\n## {Done}\n").TrimEnd()}\n{more}\n";

	public static string Back(string text, string why) => AndThen(WithState(text, Ready), $"\n{SentBack} {why}");

	/// <summary>Whether it says of anything that it was done, and since it was last sent back if it was.</summary>
	public static bool IsAnswered(string text) => Math.Max(text.LastIndexOf(SentBack, StringComparison.Ordinal), text.IndexOf($"## {Done}", StringComparison.Ordinal)) is var at and >= 0 && text[at..].Contains("\n- **", StringComparison.Ordinal);

	/// <summary>How far it is, as somebody would say it who knows what time it is.</summary>
	public static string Shown(string text, DateTime now) => Left(text, now) is { Ticks: > 0 } left ? $"ready, and can be taken in {Math.Ceiling(left.TotalMinutes):0} min" : StateOf(text).StartsWith(ReadySince, StringComparison.Ordinal) ? Ready : StateOf(text);


	/// <summary>How a part of a plan begins where it says what was done.</summary>
	public static string Item(string part) => $"- **{part}**";

	/// <summary>Whether it says what was done for a part of a plan.</summary>
	public static bool IsShown(string text, string part) => text.IndexOf($"## {Done}", StringComparison.Ordinal) is var at and >= 0 && text[at..].Contains(Item(part), StringComparison.Ordinal);

	/// <summary>How a report begins in the list of them, and that only half of it is meant if that is so.</summary>
	public static string Item(int number, bool isHalf) => $"- **{number}**{(isHalf ? " (only half of it)" : "")}";

	public static bool IsHalf(string text, int number) => text.Contains(Item(number, isHalf: true), StringComparison.Ordinal);

	public static string Since(DateTime now) => ReadySince + now.ToString(Form, CultureInfo.InvariantCulture);

	/// <summary>How long it is until it can be taken.</summary>
	public static TimeSpan Left(string text, DateTime now) => TimeOf(StateOf(text)) is { } since ? since + Grace - now : TimeSpan.Zero;


	private static DateTime? TimeOf(string state) => state.StartsWith(ReadySince, StringComparison.Ordinal)
		&& DateTime.TryParseExact(state[ReadySince.Length..], Form, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var since) ? since : null;

	// Only those that stand together with how far it is. Further down, somebody may have begun a sentence with the same word
	private static (int From, int To) HeadOf(List<string> lines)
	{
		var at = lines.FindIndex(static line => IsFor(line, "State"));
		if (at < 0)
			return (-1, -1);
		var (from, to) = (at, at + 1);
		while (from > 0 && IsPart(lines[from - 1]))
			from--;
		while (to < lines.Count && IsPart(lines[to]))
			to++;
		return (from, to);

		static bool IsPart(string line) => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('#');
	}

	private static bool IsFor(string line, string name) => line.StartsWith($"{name}:", StringComparison.OrdinalIgnoreCase);

	private static IReadOnlyList<string> NamesIn(string text, string name, char[] between)
	{
		var lines = text.Split('\n').ToList();
		var (from, to) = HeadOf(lines);
		return from < 0 || lines.FindIndex(from, to - from, line => IsFor(line, name)) is not (var at and >= 0) ? [] : lines[at][(name.Length + 1)..].Split(between, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
	}

	// Somebody may have written the group on the page, and left the line out
	private static string WithLine(string text, Regex line, string with) => line.IsMatch(text) ? line.Replace(text, _ => with, 1)
		: text.StartsWith('#') && text.IndexOf('\n') is var end and > 0 ? text.Insert(end, $"\n{with}") : $"{with}\n{text}";

	[GeneratedRegex(@"^State:[ \t]*(?<state>[^\r\n]*)", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex StateLine();

	[GeneratedRegex(@"^Reports:[^\r\n]*", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex ReportsLine();

	[GeneratedRegex("(?<![0-9])[0-9]{1,9}(?![0-9])", RegexOptions.CultureInvariant)]
	private static partial Regex Number();
}
