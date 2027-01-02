using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Logs;
using BinaryVibrance.Cairnel.Server.Plans;
using BinaryVibrance.Cairnel.Server.Questions;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>
/// Hands out the pieces of work, which is what the groups are to whoever builds them. Nobody can change a group while it makes up its mind, so that two
/// that ask at the same moment never get pieces that go against each other.
/// </summary>
internal sealed class PieceBoard(GroupStore groups, QuestionStore questions, PlanStore plans, SettledStore settled, BugStore bugs, ComputerStore computers, LogStore log)
{
	private const int MostOfEach = 50;
	private const int LongestThing = 200;

	/// <summary>How all of them stand now.</summary>
	public Standing Stand() => new(groups.All(isWithClosed: true), questions.All(), computers.All(), settled, bugs, log.OnlyFixes is not null);

	/// <summary>Begin on a piece of work.</summary>
	/// <param name="folder">Where it is going to be built, which is what whoever does that goes by.</param>
	/// <param name="by">Who begins, or null if it is a program.</param>
	/// <param name="name">Which one, or null for the one that comes first.</param>
	/// <returns>It with all that has to be known about it, or why that one can't be begun. Neither if none can, or there is none of that name.</returns>
	public Handing Take(string folder, string computer, string? by, string? name) => groups.While(() =>
	{
		var standing = Stand();
		var piece = name is null ? standing.NextFor(computer) : standing.Find(name) is { Group.Closed: null } its ? its : null;
		if (piece is null)
			return new Handing();
		if (!piece.IsReady)
			return new Handing(Problem: $"{name} is {(piece.State.Length > 0 ? $"{piece.State}, and " : "")}not ready.");
		var waits = standing.WaitsOf(piece, computer).ToList();
		if (waits.Count > 0)
			return new Handing(Waits: waits);
		if (groups.Put(piece.Name, piece.Group.Version, piece.TakenText(folder, computer), by).Group is not { } taken)
			return new Handing(Problem: "There is no room to write that down.");
		var now = new Piece(taken);
		var told = Unread(now, standing).ToList();
		// It goes along with the answer, so whoever asked has it
		Read(now, [.. told.Select(static one => one.Id)]);
		return new Handing(taken, told);
	});

	/// <summary>Write a group, if what it says of itself can be so.</summary>
	/// <param name="by">Who writes it, or null if it is a program.</param>
	/// <returns>What came of it, or why it can't be written like that, and whether that is only because nobody can begin on it now.</returns>
	public (Writing Writing, string? Problem, bool IsWaiting) Put(string name, int was, string text, string? by, Guid? heard) => groups.While(() =>
	{
		var there = groups.Find(name) is { Closed: null } open ? open : null;
		if (there is not null && there.Version != was)
			return (new Writing(null, Hindrance.Outdated), null, false);
		var (piece, before) = (new Piece((there ?? new SharedGroup(name, 0, text)) with { Text = text }), there is null ? null : new Piece(there));
		var standing = Stand();
		if (piece.SaysSomethingElse(before) && Amiss(piece, before, standing) is { } problem)
			return (default(Writing), problem, false);
		if (piece.IsTaken && before is not { IsTaken: true } && standing.WaitsByLines(piece, piece.Computer ?? "") is var waits && waits.FirstOrDefault() is { } wait)
			return (default, wait.Text, true);
		if (piece.IsTaken && before is { IsTaken: true } && standing.HeldFrom(piece).FirstOrDefault(one => !before.Alone.Contains(one.Thing, StringComparer.OrdinalIgnoreCase)) is { Thing: { } thing, Holder: { } holder })
			return (default, $"Only one may change {thing} at a time, and {holder.Name} does now. Have {name} come after that, or wait until whoever builds it lets go of {thing}.", false);
		// Somebody who has signed in can see all of it beside what they do
		if (by is null && before is { IsTaken: true } && piece.Is("fixed") && Unread(before, standing).ToList() is { Count: > 0 } unread)
			return (default, $"Whoever builds {name} hasn't read {(unread.Count == 1 ? "something" : $"{unread.Count} things")} in the log that came since, and that may change what there is to do. Read it with `cairnel news`, and say then that it is done. A command without that is too old, and has to be brought up to date first.", false);
		return (groups.Put(name, was, text, by, heard), (string?)null, false);
	});

	/// <summary>Take a group away, unless it isn't in yet and something comes after it.</summary>
	/// <returns>Why it couldn't be, if it couldn't, and in words if it is because of what comes after it.</returns>
	public (Hindrance Hindrance, string? Problem) Delete(string name, int was, string? by, Guid? heard) => groups.While(() =>
	{
		var standing = Stand();
		var next = standing.Find(name) is not { IsIn: false } ? null : standing.Open.FirstOrDefault(one => !one.IsIn && one.After.Contains(name)) is { } piece ? piece.Name : standing.Questions.FirstOrDefault(one => one.Pieces?.Contains(name) is true) is { } question ? $"question {question.Number}" : null;
		return next is null ? (groups.Delete(name, was, by, heard), (string?)null) : (Hindrance.None, $"It isn't in yet, and {next} comes after it, as if it were from then on. Take it out of {next} first.");
	});

	/// <summary>Do something to a question that may have it wait for some pieces.</summary>
	/// <param name="number">The number of it, or null if it is a new one.</param>
	/// <param name="change">What there is to do, which nobody can get ahead of.</param>
	/// <returns>What came of that, or why it can't be done.</returns>
	public (Question? Question, string? Problem) Change(int? number, QuestionChange what, Func<(Question? Question, string? Problem)> change)
	{
		if (what.Pieces is null && what.After is null)
			return change();
		return groups.While(() =>
		{
			var (standing, was) = (Stand(), number is { } there ? questions.Find(there) : null);
			if (what.Pieces?.Except(was?.Pieces ?? []).FirstOrDefault(name => standing.Find(name) is null) is { } missing)
				return (null, $"There is no piece of work called {missing} for it to wait for.");
			// Nothing waits yet for one that is new
			return was is { Closed: null } && standing.RingOf($"{number}") is null && standing.With(was.With(what, DateOnly.FromDateTime(DateTime.UtcNow))).RingOf($"{number}") is { } ring ? (null, ring) : change();
		});
	}

	/// <summary>Have a question that was closed be open again, if nothing would wait for ever then.</summary>
	/// <returns>It as it is then, or why it can't be.</returns>
	public (Question? Question, string? Problem) Reopen(int number) => groups.While(() =>
		questions.Find(number) is { Closed: not null } was && Stand().With(was with { Closed = null }).RingOf($"{number}") is { } ring ? (null, ring) : (questions.Open(number), (string?)null));

	/// <summary>What whoever builds a piece has to know and hasn't read since they began on it.</summary>
	public IEnumerable<Told> Unread(Piece piece, Standing standing)
	{
		var since = piece.TakenAt;
		// Somebody else may have had it before, without anybody having given it back
		var read = log.Glances().Where(one => one.Piece == piece.Name && one.By == piece.Builder && one.When >= since).Select(static one => one.Id).ToHashSet();
		return All().Where(one => !read.Contains(one.Id)).OrderBy(static one => one.At);

		IEnumerable<Told> All()
		{
			foreach (var entry in log.All().Where(entry => entry.Over is null && (entry.Is == Entry.Sort.Piece ? entry.Piece == piece.Name && entry.When > BeganAt(piece) : entry.IsStanding || entry.When > since)))
				yield return Told.Of(entry);
			foreach (var decision in settled.Decisions().Where(one => one.When > since))
				foreach (var edit in decision.Pages.Where(edit => piece.Parts.Contains(edit.Name)))
					yield return new Told($"{edit.Name}@{decision.Number}", Told.Sort.Changed, decision.When, $"{edit.Name}, which it builds, was changed by decision {decision.Number}: {decision.Title}", decision.By, decision.By is not null, IsOwners: true);
			foreach (var first in piece.After.Select(standing.Find).OfType<Piece>())
				foreach (var (step, last) in (first.Group.Steps ?? []).Zip((first.Group.Steps ?? []).Prepend(null)))
					if (step.When > since && Piece.WordOf(step.State) is var word && (word is "fixed" || (word is "ready" && last is not null && Piece.WordOf(last.State) is "fixed")))
						yield return new Told($"{first.Name}@{step.When.Ticks}", Told.Sort.First, step.When, word is "fixed" ? $"{first.Name}, which it comes after, is {step.State}." : $"{first.Name}, which it comes after, was sent back{(step.Why is { } why ? $": {why}" : ".")}", step.By, step.By is not null);
		}
	}

	/// <summary>Say that whoever builds a piece has looked, and which of what they hadn't read before they have now.</summary>
	public void Read(Piece piece, IReadOnlyList<string> ids) => log.Read(piece.Name, piece.Builder, ids, groups.All(isWithClosed: true).Select(static group => group.Name).ToHashSet());

	/// <summary>When anything was last heard of whoever builds a piece.</summary>
	public DateTime HeardAt(Piece piece) => log.Glances().Where(one => one.Piece == piece.Name).Select(static one => one.When)
		.Concat(log.All().Where(entry => entry.By is null && entry.As == piece.Builder && piece.Builder is not null).Select(static entry => entry.When))
		.Append(piece.TakenAt).Append(piece.Group.When ?? default).Max();

	/// <summary>What whoever builds each of the pieces hasn't read yet, as it goes by.</summary>
	public IReadOnlyDictionary<string, HashSet<string>> UnreadIn(Standing standing) => standing.Open.Where(static piece => piece.IsTaken).ToDictionary(static piece => piece.Name, piece => Unread(piece, standing).Select(static one => one.Id).ToHashSet());

	/// <summary>Whether something that was written has done all that it was for.</summary>
	/// <param name="unread">From <see cref="UnreadIn"/>.</param>
	public bool IsOver(Entry entry, Standing standing, IReadOnlyDictionary<string, HashSet<string>> unread) => entry.Over is not null || entry.Is switch
	{
		Entry.Sort.Piece => standing.Find(entry.Piece!) is not { Group.Closed: null } piece || entry.When < BeganAt(piece),
		Entry.Sort.News => !LeftOf(entry, unread).Any(),
		_ => false,
	};

	/// <summary>The pieces whose builder has to read something and hasn't yet.</summary>
	/// <param name="unread">From <see cref="UnreadIn"/>.</param>
	public static IEnumerable<string> LeftOf(Entry entry, IReadOnlyDictionary<string, HashSet<string>> unread) => unread.Where(one => one.Value.Contains($"{entry.Id}")).Select(static one => one.Key);

	// Another can have had the same name before it
	private static DateTime BeganAt(Piece piece) => piece.Group.Steps?.LastOrDefault(static step => step.State == "closed")?.When ?? DateTime.MinValue;

	// Why a piece can't say that it builds, comes after, needs or changes all that it does
	private string? Amiss(Piece piece, Piece? before, Standing standing)
	{
		if (new[] { piece.Parts, piece.After, piece.Needs, piece.Alone }.Any(static all => all.Count > MostOfEach || all.Any(static one => one.Length > LongestThing)))
			return $"A piece of work has at most {MostOfEach} of each, and none of them is longer than {LongestThing}.";
		foreach (var part in piece.Parts.Except(before?.Parts ?? []))
		{
			if (!SettledPage.IsPart(part))
				return $"{part} is no part of a plan. Those have the name of the plan in front, as in the-flood/the-dam.";
			if (plans.Objection([part]) is { } objection)
				return objection;
		}
		foreach (var after in piece.After.Except(before?.After ?? []))
		{
			if (after == piece.Name)
				return "It can't come after itself.";
			if (Standing.NumberOf(after) is { } number ? questions.Find(number) is null : standing.Find(after) is null)
				return $"There is no {(Standing.NumberOf(after) is null ? "piece of work called" : "question")} {after} for it to come after.";
		}
		// One that was there before isn't the fault of whoever writes this, and may be what they are about to undo
		return before is not null && standing.RingOf(piece.Name) is not null ? null : standing.With(piece).RingOf(piece.Name);
	}
}
