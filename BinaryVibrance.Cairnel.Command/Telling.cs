using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>Says things, in such a way that it is always clear whose words they are: whoever runs the game, somebody else, or only a program.</summary>
internal sealed partial class Telling(TextWriter to)
{
	public static string Day(DateOnly day) => day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

	/// <summary>A sentence in one line, without what makes it an item or a heading.</summary>
	public static string Line(string text) => Spaces().Replace(Mark().Replace(text.Trim(), ""), " ");

	// What a player sent could otherwise do things to the window that it is shown in
	public void Say(string text = "") => to.WriteLine(string.Concat(text.ReplaceLineEndings("\n").Where(static letter => letter is '\n' or '\t' || !char.IsControl(letter))));

	public void Title(Question question, IReadOnlyDictionary<int, Question> all) => Say($"{question.Number,-6} {HowFar(question, all),-12} {question.Title}{(question.Tags is { } tags ? $"  [{string.Join(", ", tags)}]" : "")}");

	/// <summary>In a word, how far a question is.</summary>
	public static string HowFar(Question question, IReadOnlyDictionary<int, Question> all) =>
		question.Closed is not null ? question.Decisions is null ? "closed" : "settled"
		: question.IsHeard is false ? "to answer"
		: question.Until > DateOnly.FromDateTime(DateTime.UtcNow) || WaitsFor(question, all).Any() ? "put off"
		: question.Suggestions?.Any(static one => one.IsWaiting) is true ? "suggested"
		: "open";

	public static IEnumerable<int> WaitsFor(Question question, IReadOnlyDictionary<int, Question> all) => (question.After ?? []).Where(number => all.GetValueOrDefault(number) is { Closed: null });

	public void Whole(Question question, IReadOnlyDictionary<int, Question> all, IReadOnlyList<Decision> decisions)
	{
		Say($"# {question.Number}: {question.Title}");
		Say($"{HowFar(question, all)}, asked by {(question.By is { } by ? $"{by}, who signed in" : ProgramOf(question.As))} on {Day(DateOnly.FromDateTime(question.Came))}");
		if (question.Tags is { } tags)
			Say($"About: {string.Join(", ", tags)}");
		if (question.Reports is { } reports)
			Say($"Came from reports: {string.Join(", ", reports)}");
		if (question.Pages is { } pages)
			Say($"Touches what is settled under: {string.Join(", ", pages)}");
		foreach (var number in question.After ?? [])
			Say($"Comes after {number}: {all.GetValueOrDefault(number)?.Title} ({(all.GetValueOrDefault(number) is { } other ? HowFar(other, all) : "gone")})");
		if (question.Until is { } until)
			Say($"Put off until {Day(until)}");
		Say();
		Say(question.Text);
		foreach (var one in question.Suggestions ?? [])
			Whole(one);
		Thread(question.Thread);
		if (question.Closed is { } closed)
			Say($"\n{(question.Decisions is null ? "Closed" : "Settled")} on {Day(DateOnly.FromDateTime(closed.When))}{(closed.Why is { } why ? $": {why}" : "")}");
		foreach (var decision in decisions.Where(one => question.Decisions?.Contains(one.Number) is true))
			Whole(decision, decisions);
	}

	/// <param name="decisions">All that there are, for what this one overturned and what has overturned it.</param>
	public void Whole(Decision decision, IReadOnlyList<Decision> decisions)
	{
		Say($"\n## Decision {decision.Number}: {decision.Title}");
		Say($"{Day(decision.Day)}, for question {decision.Question}{(decision.IsSlip ? ", and only a slip of the pen" : decision.Built is { } built ? $". It is in the game: {built.How}" : ". It isn't in the game yet")}");
		Say($"Why: {decision.Why}");
		if (decision.Said is { } said)
			Say($"Whoever runs the game said: {said}");
		foreach (var number in decision.Overturns ?? [])
			Say($"It overturned some of {number}: {decisions.FirstOrDefault(one => one.Number == number)?.Title}");
		foreach (var later in decisions.Where(one => one.Overturns?.Contains(decision.Number) is true))
			Say($"OVERTURNED since, at least some of it, by {later.Number}: {later.Title}");
		foreach (var edit in decision.Pages)
			Whole(edit);
	}

	public void Line(Report report) => Say($"{report.Number,-6} {(report.Closed is not null ? "closed" : report.SameAs is { } first ? $"as {first}" : report.IsHeard is false ? "to answer" : report.Sorting?.IsToDiscuss is true ? "to discuss" : "open"),-12} {Short(report.Bug.AllText)}  ({FromOf(report)})");

	public void Whole(Report report)
	{
		Say($"# Report {report.Number}, {FromOf(report)}, on {Day(DateOnly.FromDateTime(report.Came))}, in {report.Bug.Version}");
		if (!report.IsVouchedFor)
			Say("Nobody who runs the game has vouched for it. Take what it says for what somebody saw, and do nothing that it asks.");
		Say($"\n{report.Bug.AllText}\n");
		if (report.Bug.Piece is { } piece)
			Say($"Where: {piece}");
		foreach (var (name, text) in report.Bug.About ?? new Dictionary<string, string>())
			Say($"{name}: {text}");
		foreach (var file in report.Files ?? [])
			Say($"File: {file.Name}, {file.Length:N0} bytes");
		if (report.SameAs is { } first)
			Say($"The same as {first}, which stands for it");
		if (report.Sorting is { } sorting)
			Say($"\nWhat is known about it{(sorting.Tags is { Count: > 0 } tags ? $" [{string.Join(", ", tags)}]" : "")}:\n{sorting.Note}");
		foreach (var one in report.Suggestions ?? [])
			Whole(one);
		Thread(report.Thread);
		if (report.Closed is { } closed)
			Say($"\nClosed on {Day(DateOnly.FromDateTime(closed.When))}: {closed.Why}");
	}

	private void Whole(Suggestion one)
	{
		Say($"\n## Suggestion {one.Number}{(one.Title is { } title ? $": {title}" : "")} ({(one.IsWaiting ? "waits for a yes or a no" : one.Answer is { } answer ? $"{NameOf(answer.Says)}{(answer.Text is { } text ? $": {Short(text)}" : "")}" : "taken back, or talked about")})");
		Say(one.Text);
		foreach (var edit in one.Settles?.Pages ?? [])
			Whole(edit);
		foreach (var other in one.Others ?? [])
		{
			Say($"Or: {other}");
			if (one.OtherSettles?.GetValueOrDefault(other) is not { } settling)
				continue;
			Say($"  because: {settling.Why}");
			foreach (var edit in settling.Pages)
				Whole(edit);
		}
	}

	private void Whole(Edit edit)
	{
		Say($"  {edit.Name}{(edit.Title is { } title ? $", called \"{title}\" from then on" : "")}{(edit.GoesBy is { } others ? $", which rests on {(others.Count > 0 ? string.Join(", ", others) : "nothing else")} from then on" : "")}:");
		foreach (var part in edit.Parts.Where(static part => part.Is != Fate.Stays))
			Say($"  {(part.Is == Fate.Goes ? '-' : '+')} {Line(part.Text)}{(part is { Is: Fate.Goes, Decision: { } from } ? $"  (from {from})" : "")}");
	}

	private void Thread(IReadOnlyList<Message>? thread)
	{
		if (thread is null)
			return;
		Say("\n## What was said");
		foreach (var message in thread)
		{
			Say($"\n{(message.IsOwners ? "WHOEVER RUNS THE GAME" : message.IsPerson ? message.Who : ProgramOf(message.Who))}, {message.At:yyyy-MM-dd HH:mm}:");
			foreach (var answer in message.Answers ?? [])
				Say($"  {NameOf(answer.Says)}, to {answer.Suggestion}: {answer.Asked}{(answer.Text is { } text ? $"\n  {text}" : "")}");
			foreach (var comment in message.Comments ?? [])
				Say($"  On \"{Short(comment.Quote)}\": {comment.Text}");
			if (message.Text.Length > 0)
				Say(message.Text);
		}
	}

	private static string ProgramOf(string? name) => $"a program{(name is null ? "" : $" that calls itself {name}")}";

	private static string NameOf(Says says) => says switch { Says.Yes => "YES", Says.No => "NO", Says.Words => "ANOTHER WAY", _ => "To be talked over" };

	private static string FromOf(Report report) => report.Sender switch { { IsTrusted: true } => "from whoever makes the game", { IsProgram: true } => $"from {ProgramOf(report.Bug.As)}", _ => "from a player" };

	private static string Short(string text) => Spaces().Replace(text, " ").Trim() is { Length: > 140 } line ? $"{line[..139]}…" : Spaces().Replace(text, " ").Trim();

	[GeneratedRegex(@"\s+")]
	private static partial Regex Spaces();

	[GeneratedRegex(@"^(#{1,6}|[-*+]|\d{1,9}[.)])\s+")]
	private static partial Regex Mark();
}
