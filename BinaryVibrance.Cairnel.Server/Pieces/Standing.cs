using System.Globalization;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Questions;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>How all the pieces of work stand at one moment: what each of them waits for, and which comes first.</summary>
/// <param name="groups">All of them, with those that were closed a while ago.</param>
/// <param name="isOnlyFixes">Whether nothing of a plan is given out.</param>
internal sealed class Standing(IEnumerable<SharedGroup> groups, IEnumerable<Question> questions, IReadOnlyList<Computer> computers, SettledStore settled, BugStore bugs, bool isOnlyFixes)
{
	private readonly Dictionary<string, Piece> _pieces = groups.Select(static group => new Piece(group)).ToDictionary(static piece => piece.Name);
	private readonly Dictionary<int, Question> _questions = questions.ToDictionary(static question => question.Number);

	public IEnumerable<Piece> All => _pieces.Values;

	public IEnumerable<Piece> Open => All.Where(static piece => piece.Group.Closed is null);

	public IEnumerable<Question> Questions => _questions.Values.Where(static one => one.Closed is null);

	public Piece? Find(string name) => _pieces.GetValueOrDefault(name);

	/// <summary>The same, if one of the pieces were another.</summary>
	public Standing With(Piece piece) => new([.. _pieces.Values.Where(one => one.Name != piece.Name).Append(piece).Select(static one => one.Group)], _questions.Values, computers, settled, bugs, isOnlyFixes);

	/// <summary>The same, if one of the questions were another.</summary>
	public Standing With(Question question) => new(_pieces.Values.Select(static one => one.Group), _questions.Values.Where(one => one.Number != question.Number).Append(question), computers, settled, bugs, isOnlyFixes);

	/// <summary>The piece that somebody is to begin on next, if any can be.</summary>
	public Piece? NextFor(string computer) => Open.Where(piece => piece.IsReady && !WaitsOf(piece, computer).Any())
		.OrderByDescending(static piece => piece.IsUrgent).ThenByDescending(Holds).ThenBy(static piece => piece.Age).ThenBy(static piece => piece.Name, StringComparer.Ordinal).FirstOrDefault();

	/// <summary>How many others can't be begun before a piece is in, however many others are in between.</summary>
	public int Holds(Piece piece)
	{
		var (seen, left) = (new HashSet<string> { piece.Name }, new Queue<string>([piece.Name]));
		while (left.TryDequeue(out var name))
			foreach (var next in Open.Where(one => !one.IsIn && one.After.Contains(name) && seen.Add(one.Name)))
				left.Enqueue(next.Name);
		return seen.Count - 1;
	}

	/// <summary>All that keeps somebody from beginning on a piece that is ready.</summary>
	/// <param name="computer">What it would be built on, or null for what is so on every computer.</param>
	public IEnumerable<Wait> WaitsOf(Piece piece, string? computer = null)
	{
		var (name, talk) = (piece.Name, piece.Group.Talk);
		if (talk is { IsHeard: false })
			yield return new Wait(Wait.Sort.Said, $"Somebody has said something about {name} that nobody has done anything about.");
		if (talk?.Suggestions.FirstOrDefault(talk.IsWaiting) is { } open)
			yield return new Wait(Wait.Sort.Answer, $"Whoever runs the game has to say first what they want of {name}/{open.Number}.", $"{name}/{open.Number}");
		if (bugs.Unconfirmed(piece.Group.Numbers) is { } strange)
			yield return new Wait(Wait.Sort.Answer, $"Whoever runs the game has to say first that {strange} is to be dealt with.", $"{strange}");
		foreach (var question in QuestionsOf(piece))
			yield return new Wait(Wait.Sort.Question, $"It waits for question {question.Number} to be settled: {question.Title}", $"{question.Number}");
		foreach (var wait in WaitsByLines(piece, computer))
			yield return wait;
		if (piece.WaitsUntil is { } until)
			yield return new Wait(Wait.Sort.Time, $"{name} was only just made ready, and more may still belong to it.", Until: until);
	}

	/// <summary>The same, but only what the lines of its text about that say, which hold for whoever takes it in whichever way.</summary>
	public IEnumerable<Wait> WaitsByLines(Piece piece, string? computer)
	{
		if (isOnlyFixes && piece.Parts.Count > 0)
			yield return new Wait(Wait.Sort.Fixes, "Only fixes are given out for now, and it is a piece of a plan.");
		foreach (var part in piece.Parts)
			if (HindranceOf(part) is { } hindrance)
				yield return new Wait(Wait.Sort.Part, hindrance, part);
		foreach (var after in piece.After)
		{
			if (NumberOf(after) is { } number)
			{
				if (IsOpen(number))
					yield return new Wait(Wait.Sort.Question, $"It comes after question {number}, which isn't settled: {_questions[number].Title}", after);
			}
			else if (Find(after) is { IsIn: false } first)
			{
				yield return new Wait(Wait.Sort.Piece, $"It comes after {after}, which {(first.IsTaken ? $"is being built{OnComputer(first)}" : "nobody has begun on")}.", after);
			}
		}
		foreach (var (thing, holder) in HeldFrom(piece))
			yield return new Wait(Wait.Sort.Alone, $"Only one may change {thing} at a time, and {holder.Name} does now.", holder.Name);
		foreach (var thing in piece.Needs)
		{
			var those = computers.Where(one => one.Has.Contains(thing)).Select(static one => one.Name).ToList();
			if (those.Count == 0)
				yield return new Wait(Wait.Sort.Needs, $"It needs {thing}, and no computer has said that it has that.", thing);
			else if (computer is not null && !those.Contains(computer, StringComparer.OrdinalIgnoreCase))
				yield return new Wait(Wait.Sort.Needs, $"It needs {thing}, which {computer} hasn't said that it has. {string.Join(" and ", those)} {(those.Count == 1 ? "has" : "have")}.", thing);
		}
	}

	/// <summary>
	/// Why some things would wait for each other for ever, if they would. Somebody who already builds a piece may have it come after another, and that one
	/// may need what the first one has. One that is in counts as well, as it may be sent back.
	/// </summary>
	/// <param name="start">The name of a piece or the number of a question, which has to be one of them.</param>
	public string? RingOf(string start)
	{
		// The shortest is the easiest to understand
		var (came, left) = (new Dictionary<string, (string From, string Why, string? LetGo)>(), new Queue<string>([start]));
		while (left.TryDequeue(out var one))
		{
			foreach (var (next, why, letGo) in Firsts(one))
			{
				if (next == start)
				{
					var all = new List<(string Why, string? LetGo)> { (why, letGo) };
					for (var at = one; at != start; at = came[at].From)
						all.Insert(0, (came[at].Why, came[at].LetGo));
					return $"They would wait for each other, and none of them would ever be begun: {string.Join(", ", all.Select(static step => step.Why))}. {all.Select(static step => step.LetGo).FirstOrDefault(static step => step is not null) ?? "One of those has to go."}";
				}
				if (came.TryAdd(next, (one, why, letGo)))
					left.Enqueue(next);
			}
		}
		return null;
	}

	/// <summary>The number that a piece comes after, if it is that and not a name.</summary>
	public static int? NumberOf(string after) => int.TryParse(after, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

	private static string OnComputer(Piece piece) => piece.Computer is { } computer ? $" on {computer}" : "";

	private bool IsOpen(int question) => _questions.GetValueOrDefault(question) is { Closed: null };

	// Those that one of its reports led to. One that can only be answered once it is in, such as whether it is right now, doesn't hold it back
	private IEnumerable<Question> QuestionsOf(Piece piece) => LedToBy(piece).Where(question => !IsAfter(question, piece));

	// Unless only the other half of a report is meant
	private IEnumerable<Question> LedToBy(Piece piece) => piece.Group.Numbers.Where(number => !piece.IsHalfOf(number)).SelectMany(number => Questions.Where(one => one.Reports?.Contains(number) is true)).Distinct();

	private bool IsAfter(Question question, Piece piece)
	{
		var (seen, left) = (new HashSet<string>(), new Queue<string>([$"{question.Number}"]));
		while (left.TryDequeue(out var one))
		{
			var firsts = NumberOf(one) is { } number ? (_questions[number].After ?? []).Select(static first => $"{first}").Concat(_questions[number].Pieces ?? []) : Find(one) is { } its ? its.After.Concat(LedToBy(its).Select(static led => $"{led.Number}")) : [];
			foreach (var first in firsts.Where(first => NumberOf(first) is { } other ? IsOpen(other) : Find(first) is { IsIn: false }))
				if (first == piece.Name)
					return true;
				else if (seen.Add(first))
					left.Enqueue(first);
		}
		return false;
	}

	/// <summary>What a piece has by itself that somebody else is changing just now.</summary>
	public IEnumerable<(string Thing, Piece Holder)> HeldFrom(Piece piece) => piece.Alone.SelectMany(thing => Open.Where(one => one.IsTaken && one.Name != piece.Name && one.Alone.Contains(thing, StringComparer.OrdinalIgnoreCase)).Select(one => (thing, one)));

	private string? HindranceOf(string part) => settled.Find(part) switch
	{
		null => $"Nobody has said yes to {part} yet.",
		{ Parts.Count: 0 } => $"{part} says nothing any more, so there is nothing of it to build.",
		{ ToCheck: { Count: > 0 } changed } => $"Somebody has to look first whether {part} still holds, as {string.Join(" and ", changed)} changed what it rests on.",
		_ => null,
	};

	// All that has to be over before one of them can go on, each with why, and with what there is to do about it if there is more to it than taking that out
	private IEnumerable<(string Next, string Why, string? LetGo)> Firsts(string one)
	{
		if (NumberOf(one) is { } number)
		{
			if (_questions.GetValueOrDefault(number) is not { Closed: null } question)
				yield break;
			foreach (var first in (question.After ?? []).Where(IsOpen))
				yield return ($"{first}", $"question {number} comes after question {first}", null);
			foreach (var first in (question.Pieces ?? []).Where(name => Find(name) is { Group.Closed: null }))
				yield return (first, $"question {number} comes after {first}", null);
			yield break;
		}
		if (Find(one) is not { Group.Closed: null } piece)
			yield break;
		foreach (var after in piece.After.Where(after => NumberOf(after) is { } first ? IsOpen(first) : Find(after) is { Group.Closed: null }))
			yield return (after, $"{one} comes after {(NumberOf(after) is null ? "" : "question ")}{after}", null);
		// Whoever has begun on it has all that it waited for but for what it comes after since
		if (piece.IsTaken || piece.IsIn)
			yield break;
		foreach (var (thing, holder) in HeldFrom(piece))
			yield return (holder.Name, $"{one} changes {thing}, which {holder.Name} has until it is in", $"{holder.Name} has to be done with {thing} first, and let go of it.");
	}
}
