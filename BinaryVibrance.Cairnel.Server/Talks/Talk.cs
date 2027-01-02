using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What is said about something, and what there is to decide about it, oldest first. <see cref="SeenTalk"/> is how it is sent out.</summary>
/// <param name="Heard">When a program last did anything about it but say something, if one has.</param>
/// <param name="IsAsked">Whether somebody began it, and not a program, so that it waits for one before anything is said.</param>
public sealed record Talk(IReadOnlyList<Message> Messages, IReadOnlyList<Suggestion> Suggestions, DateTime? Heard = null, bool IsAsked = false)
{
	private const int MostMessages = 500;
	private const int MostSuggestions = 100;
	private const int MostLetters = 1 << 19;
	private const long MostSealed = 8 << 20;

	internal static readonly Talk None = new([], []);

	/// <summary>Whether no program has to do anything about what somebody said last.</summary>
	internal bool IsHeard => Messages.LastOrDefault() is { } last ? !last.IsPersons || Heard > last.When : !IsAsked || Heard is not null;

	/// <summary>Whether everything that was suggested has been turned down.</summary>
	internal bool IsDeclined => Suggestions.Any(static one => !one.IsWithdrawn) && Suggestions.All(one => one.IsWithdrawn || AnswerTo(one) is (Answer { Says: Says.No }, _));

	/// <summary>How many bytes there are of what the server never looks into.</summary>
	internal long Sealed => SealedIn(Suggestions) + SealedIn(Messages);

	/// <summary>
	/// Whether there is more in it than there may be, as all of it but what is sealed is held in memory. Whoever runs the game has as much room as
	/// everybody else together, so that nobody can keep them from deciding by saying a lot.
	/// </summary>
	internal bool IsTooMuch
	{
		get
		{
			var (theirs, others) = (Messages.Where(static one => one.IsOwners).ToList(), Messages.Where(static one => !one.IsOwners).ToList());
			return theirs.Count > MostMessages || theirs.Sum(static one => one.Length) > MostLetters || SealedIn(theirs) > MostSealed
				|| others.Count > MostMessages || Suggestions.Count > MostSuggestions || others.Sum(static one => one.Length) + Suggestions.Sum(static one => one.Length) > MostLetters || SealedIn(Suggestions) > MostSealed;
		}
	}

	/// <summary>It once a program has done something about what was said.</summary>
	internal Talk Hear() => this with { Heard = DateTime.UtcNow };

	/// <summary>The same, for a program that says how far it had read.</summary>
	/// <param name="id">The last message that it knows of, or nothing if there was none.</param>
	/// <returns>It as it is if somebody has said more since, which it can't have done anything about.</returns>
	internal Talk HearUntil(string id)
	{
		var at = Messages.TakeWhile(said => said.Id != id).Count();
		return (id.Length > 0 && at == Messages.Count) || Messages.Skip(id.Length > 0 ? at + 1 : 0).Any(static said => said.IsPersons) ? this : Hear();
	}

	internal Suggestion? Find(int number) => Suggestions.FirstOrDefault(one => one.Number == number);

	/// <summary>
	/// Whether a suggestion waits for whoever runs the game to decide. One that they talk over waits for an answer: what anybody else says about it, or a
	/// program about nothing in particular.
	/// </summary>
	internal bool IsWaiting(Suggestion suggestion) => !suggestion.IsWithdrawn && IsReady(suggestion) && AnswerTo(suggestion) is not (Answer { Says: not Says.Talk }, _)
		&& Messages.LastOrDefault(said => said.IsAbout(suggestion) || said is { IsPersons: false, Suggestion: null }) is not { IsOwners: true };

	/// <summary>
	/// Whether nothing has to be answered before a suggestion. It takes for granted that those before it are said yes to, so once something else is said to
	/// one of them, it has to be made again first.
	/// </summary>
	internal bool IsReady(Suggestion suggestion) => suggestion.After?.All(number => Find(number) is not { IsWithdrawn: false } first
		|| (AnswerTo(first) is var (answer, message) && (answer.Says == Says.Yes || (answer.Says != Says.Talk && suggestion.When > message.When)))) is not false;

	/// <summary>Why a message can't answer something yet, or null if it can. It can answer what comes first along with what comes after that.</summary>
	internal string? Hindrance(Message message) => Messages.Any(said => said.Id == message.Id) || Say(message) is not { } said || (message.Answers ?? []).Where(static answer => answer.Says != Says.Talk).Select(answer => Find(answer.Suggestion)!).FirstOrDefault(one => !said.IsReady(one)) is not { } early ? null
		: $"Suggestion {early.Number} takes for granted what {string.Join(" and ", early.After!)} would do. Say yes to that first, or wait until it has been made again.";

	/// <summary>What was last said to a suggestion as it is now, if anything was.</summary>
	internal (Answer Answer, Message Message)? AnswerTo(Suggestion suggestion)
	{
		for (var at = Messages.Count - 1; at >= 0; at--)
			if (Messages[at].Answers?.FirstOrDefault(one => one.Suggestion == suggestion.Number && one.Version == suggestion.Version) is { } answer)
				return (answer, Messages[at]);
		return null;
	}

	/// <summary>What a message changes in what is settled, by what it answers.</summary>
	internal IEnumerable<(Suggestion Suggestion, string Title, Settling Settling)> ChosenBy(Message message) =>
		from answer in message.Answers ?? []
		let suggestion = Find(answer.Suggestion)
		where suggestion is { IsWithdrawn: false } && suggestion.Version == answer.Version
		let settling = suggestion.SettledBy(answer)
		where settling is not null
		select (suggestion, answer.Says == Says.Yes ? suggestion.Short : answer.Text!, settling);

	/// <summary>Say something.</summary>
	/// <returns>It with that, or null if something that it answers isn't as it was any more.</returns>
	internal Talk? Say(Message message)
	{
		if (Messages.Any(said => said.Id == message.Id))
			return this;
		if (message.Suggestion is { } about && Find(about) is null)
			return null;
		var answers = new List<Answer>();
		foreach (var answer in message.Answers ?? [])
		{
			if (Find(answer.Suggestion) is not { IsWithdrawn: false } suggestion || suggestion.Version != answer.Version)
				return null;
			answers.Add(answer with { Asked = suggestion.Short });
		}
		return this with { Messages = [.. Messages, message with { Answers = answers.Count > 0 ? answers : null }] };
	}

	/// <summary>Take the last word back.</summary>
	/// <param name="from">Whose it has to be, as in <see cref="Message.From"/>.</param>
	/// <returns>It without that, or null if somebody has suggested something or a program has done something about it since, or it isn't theirs.</returns>
	internal Talk? TakeBack(string id, string from) => Messages.LastOrDefault() is { } last && last.Id == id && last.From == from && !(Heard > last.When) && Suggestions.All(one => one.When <= last.When) ? this with { Messages = [.. Messages.SkipLast(1)] } : null;

	/// <summary>Suggest something more.</summary>
	/// <param name="version">What version of it this is, which comes from <see cref="ITopics{TId, T}.NextVersion"/>.</param>
	/// <param name="make">Makes it, with the number that it gets.</param>
	internal Talk Suggest(int version, Func<int, Suggestion> make) => this with { Suggestions = [.. Suggestions, make(Suggestions.Count + 1) with { Version = version }] };

	/// <summary>Have a suggestion be another.</summary>
	/// <param name="was">The version that it was made from.</param>
	/// <param name="version">What version of it this is.</param>
	/// <returns>It with that, or null if somebody else has changed it first, or it isn't there.</returns>
	internal Talk? Change(int number, int was, int version, Suggestion other)
	{
		if (Find(number) is not { IsWithdrawn: false } suggestion || suggestion.Version != was)
			return null;
		var isAnswered = Messages.Any(said => said.IsOwners && (said.IsAbout(suggestion) || (said is { Suggestion: null, Answers: null } && said.When > suggestion.When)));
		var changed = other with { Number = number, Version = version, Before = Earlier.Of(suggestion, other, isAnswered) };
		return this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? changed : one)] };
	}

	/// <summary>Have nobody have to decide about a suggestion any more.</summary>
	/// <returns>It without that, or null if it isn't there.</returns>
	internal Talk? Withdraw(int number) => Find(number) is { IsWithdrawn: false } ? this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? one with { IsWithdrawn = true } : one)] } : null;

	private static long SealedIn(IEnumerable<Suggestion> suggestions) => suggestions.Sum(static one => (long)one.Sealed);

	private static long SealedIn(IEnumerable<Message> messages) => messages.Sum(static one => one.Answers?.Sum(static answer => (long)answer.Sealed) ?? 0);
}
