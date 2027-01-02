namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What is said about something, and what there is to decide about it, oldest first. <see cref="SeenTalk"/> is how it is sent out.</summary>
/// <param name="Heard">When a program last did anything about it but say something, if one has.</param>
public sealed record Talk(IReadOnlyList<Message> Messages, IReadOnlyList<Suggestion> Suggestions, DateTime? Heard = null)
{
	private const int MostMessages = 1000;
	private const int MostSuggestions = 100;
	private const long MostSealed = 8 << 20;

	internal static readonly Talk None = new([], []);

	/// <summary>Whether no program has to do anything about what somebody said last.</summary>
	internal bool IsHeard => Messages.LastOrDefault() is not { IsOwners: true } last || Heard > last.When;

	/// <summary>Whether everything that was suggested has been turned down.</summary>
	internal bool IsDeclined => Suggestions.Any(static one => !one.IsWithdrawn) && Suggestions.All(one => one.IsWithdrawn || AnswerTo(one) is (Answer { Says: Says.No }, _));

	/// <summary>How many bytes there are of what the server never looks into.</summary>
	internal long Sealed => Suggestions.Sum(static one => (long)one.Sealed) + Messages.Sum(static one => one.Answers?.Sum(static answer => (long)answer.Sealed) ?? 0);

	// Null if there is too much in it
	private Talk? Sound => Messages.Count <= MostMessages && Suggestions.Count <= MostSuggestions && Sealed <= MostSealed ? this : null;

	internal Suggestion? Find(int number) => Suggestions.FirstOrDefault(one => one.Number == number);

	/// <summary>
	/// Whether a suggestion waits for somebody to decide. One that is talked over waits for whoever made it, until a program has said something to that,
	/// about it or about nothing in particular.
	/// </summary>
	internal bool IsWaiting(Suggestion suggestion) => !suggestion.IsWithdrawn && AnswerTo(suggestion) is not (Answer { Says: not Says.Talk }, _)
		&& Messages.LastOrDefault(said => said.IsAbout(suggestion) || said is { IsOwners: false, Suggestion: null }) is not { IsOwners: true };

	/// <summary>What was last said to a suggestion as it is now, if anything was.</summary>
	internal (Answer Answer, Message Message)? AnswerTo(Suggestion suggestion)
	{
		for (var at = Messages.Count - 1; at >= 0; at--)
			if (Messages[at].Answers?.FirstOrDefault(one => one.Suggestion == suggestion.Number && one.Version == suggestion.Version) is { } answer)
				return (answer, Messages[at]);
		return null;
	}

	/// <summary>Say something.</summary>
	/// <returns>It with that, or null if there is no room, or if something that it answers isn't as it was any more.</returns>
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
		return (this with { Messages = [.. Messages, message with { Answers = answers.Count > 0 ? answers : null }] }).Sound;
	}

	/// <summary>Take the last word back.</summary>
	/// <param name="by">Whose it has to be, or null for that of a program.</param>
	/// <returns>It without that, or null if somebody has suggested something or a program has done something about it since, or it isn't theirs.</returns>
	internal Talk? TakeBack(string id, string? by) => Messages.LastOrDefault() is { IsTrusted: false } last && last.Id == id && last.By == by && !(Heard > last.When) && Suggestions.All(one => one.When <= last.When) ? this with { Messages = [.. Messages.SkipLast(1)] } : null;

	/// <summary>Suggest something more.</summary>
	/// <param name="make">Makes it, with the number that it gets.</param>
	/// <returns>It with that, or null if there is no room.</returns>
	internal Talk? Suggest(Func<int, Suggestion> make) => (this with { Suggestions = [.. Suggestions, make(Suggestions.Count + 1)] }).Sound;

	/// <summary>Have a suggestion be another.</summary>
	/// <param name="was">The version that it was made from.</param>
	/// <returns>It with that, or null if there is no room, or somebody else has changed it first, or it isn't there.</returns>
	internal Talk? Change(int number, int was, Func<Suggestion> change)
	{
		if (Find(number) is not { IsWithdrawn: false } suggestion || suggestion.Version != was)
			return null;
		var changed = change() with { Number = number, Version = was + 1 };
		return (this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? changed : one)] }).Sound;
	}

	/// <summary>Have nobody have to decide about a suggestion any more.</summary>
	/// <returns>It without that, or null if it isn't there.</returns>
	internal Talk? Withdraw(int number) => Find(number) is { IsWithdrawn: false } ? this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? one with { IsWithdrawn = true } : one)] } : null;
}
