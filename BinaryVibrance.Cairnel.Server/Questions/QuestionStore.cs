using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Plans;
using BinaryVibrance.Cairnel.Server.Settled;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Questions;

/// <summary>
/// Every question that was ever asked about a game, each in a folder under its number. None goes by itself, as what was turned down is worth as much
/// later as what was decided.
/// </summary>
public sealed class QuestionStore : ITopics<int, Question>
{
	/// <summary>The most that there can be that programs asked and that are open, so that one that goes astray doesn't bury the rest.</summary>
	public const int MostOfPrograms = 300;

	// What is written of them is held in memory, all of it
	private const long MostOfAll = 64 << 20;
	// Whoever runs the game can always ask and answer, however much everybody else has written
	private const long MostOfOthers = MostOfAll / 2;
	private const string Said = "question.json";

	private readonly string _folder;
	private readonly BugStore _bugs;
	private readonly SettledStore _settled;
	private readonly PlanStore _plans;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<int, Held> _questions = [];

	private long Length => _questions.Values.Sum(static held => held.Length);

	/// <param name="bugs">The bug reports that they came from, along with which they are counted.</param>
	/// <param name="settled">What they come to.</param>
	/// <param name="plans">The plans that some of them settle a part of.</param>
	public QuestionStore(string folder, BugStore bugs, SettledStore settled, PlanStore plans)
	{
		(_folder, _bugs, _settled, _plans) = (folder, bugs, settled, plans);
		Directory.CreateDirectory(folder);
		foreach (var file in new DirectoryInfo(folder).EnumerateFiles(Said, SearchOption.AllDirectories))
		{
			var question = Json.Read<Question>(file.FullName);
			_questions[question.Number] = new Held(question, file.Length);
		}
		// The server was stopped halfway, before it had written the yes, or after that had been taken back
		settled.Forget([.. settled.Decisions().Where(decision => Find(decision.Question)?.Talk?.Messages.Any(said => said.Id == decision.Message) is not true).Select(static decision => decision.Number)]);
	}

	/// <summary>Every question that there is, oldest first.</summary>
	public IReadOnlyList<Question> All()
	{
		lock (_lock)
			return [.. _questions.Values.Select(static held => held.Question)];
	}

	/// <inheritdoc/>
	public Question? Find(int number)
	{
		lock (_lock)
			return _questions.GetValueOrDefault(number)?.Question;
	}

	/// <summary>The open questions, by each page that they are about, with whether they suggest what that would say and nobody has settled it or turned it down.</summary>
	internal ILookup<string, (int Question, bool IsSuggested)> Asking()
	{
		var open = All().Where(static one => one.Closed is null).ToList();
		return open.SelectMany(static one => (one.Talk?.Suggestions ?? []).Where(its => !its.IsWithdrawn && !(one.Talk!.AnswerTo(its) is var (answer, _) && (answer.Says == Says.No || its.SettledBy(answer) is not null)))
				.SelectMany(static its => (its.OtherSettles?.Values ?? []).Prepend(its.Settles)).SelectMany(static settling => settling?.Pages ?? []).Select(page => (page.Name, one.Number, IsSuggested: true)))
			.Concat(open.SelectMany(static one => (one.Pages ?? []).Select(page => (Name: page, one.Number, IsSuggested: false))))
			.ToLookup(static one => one.Name, static one => (one.Number, one.IsSuggested));
	}

	/// <summary>Do something that depends on which pages somebody still has to say yes or no to, while nobody can ask about or settle any other.</summary>
	/// <param name="change">What to do, with the names of those pages.</param>
	internal T WhileNoneIsAsked<T>(Func<IReadOnlySet<string>, T> change)
	{
		lock (_lock)
			return change(Asking().Where(static page => page.Any(static one => one.IsSuggested)).Select(static page => page.Key).ToHashSet());
	}

	/// <summary>Ask a question.</summary>
	/// <param name="by">Who does, or null if it is a program.</param>
	/// <returns>It, or why it can't be asked.</returns>
	internal (Question? Question, string? Problem) Ask(QuestionChange what, string? by)
	{
		lock (_lock)
		{
			if (by is null && _questions.Values.Count(static held => held.Question is { By: null, Closed: null }) >= MostOfPrograms)
				return (null, $"There are {MostOfPrograms} open already that programs asked.");
			if (Problem(null, what, by) is { } problem)
				return (null, problem);
			var now = DateTime.UtcNow;
			return (Write(new Question(_bugs.NextNumber(), now, what.Title!.Trim(), what.Text!.Trim(), now, By: by, As: by is null ? what.As : null, Talk: by is null ? null : Talk.None with { IsAsked = true }).With(what, DateOnly.FromDateTime(now))), null);
		}
	}

	/// <summary>Have some of what a question says be another.</summary>
	/// <param name="by">Who does, or null if it is a program.</param>
	/// <returns>It as it is now, or why it can't be. Neither if there is none of that number.</returns>
	/// <remarks>What somebody said still waits for a program then, unless that says how far it has read.</remarks>
	internal (Question? Question, string? Problem) Change(int number, QuestionChange change, string? by)
	{
		lock (_lock)
		{
			if (Find(number) is not { } question)
				return (null, null);
			if (Problem(question, change, by) is { } problem)
				return (null, problem);
			var now = question.With(change, DateOnly.FromDateTime(DateTime.UtcNow));
			if (by is null && change.Heard is { } last && question.Talk is { IsHeard: false } talk)
				now = now with { Talk = talk.HearUntil(last) };
			return now.Talk is { IsHeard: false } && by is null && change.Heard is not null ? (null, "Somebody has said something more since. Read that first.") : (Write(now), null);
		}
	}

	/// <summary>Say that there is nothing to settle about a question, or nothing any more.</summary>
	/// <param name="by">Who says so, or null if it is a program, which can't while somebody has said something that no program has answered.</param>
	/// <returns>It as it is now, or why it can't be closed. Neither if there is none of that number.</returns>
	internal (Question? Question, string? Problem) Close(int number, string? by, string why)
	{
		lock (_lock)
		{
			return Find(number) is not { } question ? (null, null)
				: question.Closed is not null ? (question, null)
				: by is null && question.Talk is { IsHeard: false } ? (null, "Somebody has said something about it that nobody has answered yet.")
				: (Write(question.DealtWith(by) with { Closed = new Closing(DateTime.UtcNow, by, why) }), null);
		}
	}

	/// <summary>Have a question that was settled or closed be open again. What was decided stays decided until something else is.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	internal Question? Open(int number)
	{
		lock (_lock)
			return Find(number) is not { } question ? null : question.Closed is null ? question : Write(question with { Closed = null });
	}

	/// <summary>Let go of a question, with all that was said about it. One that something was decided by is never gone.</summary>
	/// <returns>Whether it is gone, or null if there is none of that number.</returns>
	internal bool? Delete(int number)
	{
		lock (_lock)
		{
			if (Find(number) is not { } question)
				return null;
			if (question.Decisions is not null)
				return false;
			Directory.Delete(PathOf(number), recursive: true);
			return _questions.Remove(number);
		}
	}

	/// <inheritdoc/>
	/// <remarks>A yes makes the change that it is a yes to before it is written down itself, and that is undone before anything else once the yes is taken back.</remarks>
	public Question? Change(int number, Func<Question, Question?> change)
	{
		lock (_lock)
		{
			if (Find(number) is not { } was || change(was) is not { } now)
				return null;
			if (ReferenceEquals(was, now))
				return was;
			var made = new List<int>();
			try
			{
				if (now.Talk?.Messages is [.., { Answers: not null } last] && was.Talk?.Messages.Any(said => said.Id == last.Id) is not true)
					foreach (var (suggestion, title, settling) in now.Talk.ChosenBy(last))
						made.Add(_settled.Decide(new Decision(_bugs.NextNumber(), last.When, title, settling.Why ?? suggestion.Text, [], number, suggestion.Number, last.Id, last.By, WordsOf(last, suggestion)), settling).Number);
				var written = Write(made.Count > 0 ? now with { Decisions = [.. now.Decisions ?? [], .. made] } : now);
				_settled.Forget([.. (was.Decisions ?? []).Except(written.Decisions ?? [])]);
				return written;
			}
			catch
			{
				// Nobody is told that it came through, so nothing may be settled by it
				if (ReferenceEquals(Find(number), was))
					_settled.Forget(made);
				throw;
			}
		}
	}

	/// <inheritdoc/>
	/// <remarks>It may have come from what a stranger sent and nobody has confirmed, and no key decides about that.</remarks>
	public bool NeedsSomebody(Question topic, string? by) => by is null && _bugs.Unconfirmed(topic.Reports ?? []) is not null;

	/// <inheritdoc/>
	/// <remarks>No question ever has the number of another, so each can count for itself.</remarks>
	public int NextVersion(int was) => was + 1;

	/// <inheritdoc/>
	/// <remarks>What was decided by that is undone, if nothing has come of it yet.</remarks>
	public Question? TakeBack(Question topic, string id, string from)
	{
		if (topic.Talk?.TakeBack(id, from) is not { } talk)
			return null;
		var (when, made) = (topic.Talk.Messages[^1].When, (topic.Decisions ?? []).Where(number => _settled.Find(number)?.Message == id).ToList());
		if (!_settled.IsLast(made))
			return null;
		var left = (topic.Decisions ?? []).Except(made).ToList();
		return topic with { Talk = talk, Closed = topic.Closed?.When == when ? null : topic.Closed, Decisions = left.Count > 0 ? left : null };
	}

	/// <inheritdoc/>
	public string? Objection(Question topic, Message message) => topic.Talk is not { } talk || talk.Messages.Any(said => said.Id == message.Id) ? null
		: message.Answers?.Select(answer => Kept(topic, answer.Suggestion)).FirstOrDefault(static why => why is not null)
			?? _plans.Objection(talk.ChosenBy(message).SelectMany(static one => one.Settling.Pages).Select(static page => page.Name)) ?? _settled.Objection(talk.ChosenBy(message).Select(static one => one.Settling));

	/// <inheritdoc/>
	/// <remarks>What something was settled by says how it came to that. To settle it once more would do the same again, or leave a decision that nobody said yes to.</remarks>
	public string? Kept(Question topic, int suggestion) => topic.Closed is not null ? "It has been settled or closed, and stays as it was. Open it again first."
		: topic.Talk is { } talk && talk.Find(suggestion) is { } one && talk.AnswerTo(one) is var (answer, _) && one.SettledBy(answer) is not null ? "That has been settled already, and stays as it was said. Something else has to be suggested for it to change."
		: null;

	/// <inheritdoc/>
	/// <remarks>Whoever says yes to something about a question settles it, so it has to say what would be settled.</remarks>
	(Suggestion? Suggestion, string? Problem) ITopics<int, Question>.Shape(Suggestion suggestion, Suggesting what)
	{
		if (what.Settles is not { } proposal)
			return (null, "What is suggested about a question has to say what would be settled by a yes: the pages that it changes, and what they would say.");
		if (_plans.Objection((what.OtherSettles?.Values ?? []).Prepend(proposal).SelectMany(static one => one.Pages).Select(static page => page.Name)) is { } amiss)
			return (null, amiss);
		var (settling, problem) = _settled.Compare(proposal);
		if (settling is null)
			return (null, problem);
		var others = new Dictionary<string, Settling>();
		foreach (var (other, its) in what.OtherSettles ?? new Dictionary<string, Proposal>())
		{
			(var another, problem) = _settled.Compare(its);
			if (another is null)
				return (null, problem);
			others.Add(other.Trim(), another);
		}
		return (suggestion with { Settles = settling, OtherSettles = others.Count > 0 ? others : null }, null);
	}

	/// <inheritdoc/>
	public bool MakeRoom(long length, bool isOwners)
	{
		lock (_lock)
			return Length + length <= (isOwners ? MostOfAll : MostOfOthers);
	}

	/// <inheritdoc/>
	public void Keep(int id, string name, JsonElement? contents)
	{
		lock (_lock)
		{
			if (contents is { } there)
				Json.Write(SealedPathOf(id, name), there);
			else
				File.Delete(SealedPathOf(id, name));
		}
	}

	/// <inheritdoc/>
	public JsonElement? Open(int id, string name)
	{
		lock (_lock)
			return File.Exists(SealedPathOf(id, name)) ? Json.Read<JsonElement>(SealedPathOf(id, name)) : null;
	}

	// Another way that was chosen is what the decision is called already, and nothing that they said
	private static string? WordsOf(Message message, Suggestion suggestion) =>
		string.Join("\n\n", new[] { message.Answers?.FirstOrDefault(one => one.Suggestion == suggestion.Number && one.Says == Says.Yes)?.Text, message.Text }.Where(static text => !string.IsNullOrWhiteSpace(text))) is { Length: > 0 } words ? words : null;

	// Why it can't say that, if it can't
	private string? Problem(Question? question, QuestionChange change, string? by)
	{
		if (question is { Closed: not null })
			return change.IsOnlyHeard ? null : "It has been settled or closed, and stays as it was. Open it again first.";
		if (question is { Decisions: not null } && (change.Title ?? change.Text) is not null)
			return "Something was decided by it, so what was asked stays as it was.";
		// It would be theirs to decide by a key then, which it isn't while it came from a stranger
		if (by is null && change.Reports is { } left && _bugs.Unconfirmed((question?.Reports ?? []).Except(left)) is { } strange)
			return $"Nobody has confirmed {strange} yet, so only somebody who has signed in can say that it isn't about that.";
		// Those that it has already may have been dealt with and gone long ago
		var reports = (change.Reports ?? []).Except(question?.Reports ?? []).Where(report => _bugs.Find(report) is null).ToList();
		var after = (change.After ?? []).Where(other => !_questions.ContainsKey(other)).ToList();
		// Those that were quoted before may be gone by now
		var misquoted = (change.Quotes ?? new Dictionary<int, string>()).Where(quote => (change.Reports ?? question?.Reports)?.Contains(quote.Key) is not true || (question?.Quotes?.GetValueOrDefault(quote.Key) != quote.Value.Trim() && _bugs.Find(quote.Key)?.Bug.Says(quote.Value) is not true)).Select(static quote => quote.Key).ToList();
		return reports is [var missing, ..] ? $"There is no report {missing}."
			: misquoted is [var wrong, ..] ? $"Nobody wrote that in report {wrong}, or it isn't about that one. Its words can only be quoted as they are."
			: after is [var none, ..] ? $"There is no question {none} for it to wait for."
			: question is not null && change.After?.Any(other => WaitsFor(other, question.Number)) is true ? "They would wait for each other, and neither would ever be asked."
			: null;
	}

	private bool WaitsFor(int number, int other)
	{
		var (seen, left) = (new HashSet<int>(), new Queue<int>([number]));
		while (left.TryDequeue(out var one))
		{
			if (one == other)
				return true;
			if (seen.Add(one))
				foreach (var next in Find(one)?.After ?? [])
					left.Enqueue(next);
		}
		return false;
	}

	// The disk first, so that nothing looks done that a restart would undo
	private Question Write(Question question)
	{
		Directory.CreateDirectory(PathOf(question.Number));
		_questions[question.Number] = new Held(question, Json.Write(Path.Combine(PathOf(question.Number), Said), question));
		return question;
	}

	private string PathOf(int number) => Path.Combine(_folder, $"{number}");

	private string SealedPathOf(int number, string name) => Path.Combine(PathOf(number), $"{name}.json");

	/// <param name="Said">How many bytes there are of what is written of it.</param>
	private sealed record Held(Question Question, long Said)
	{
		public long Length => Said + (Question.Talk?.Sealed ?? 0);
	}
}
