namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What is said about something, and what there is to decide about it, oldest first.</summary>
/// <param name="Heard">When a program last did anything about it but say something, if one has.</param>
public sealed record Talk(IReadOnlyList<Message> Messages, IReadOnlyList<Suggestion> Suggestions, DateTime? Heard = null)
{
	private const int MostMessages = 1000;
	private const int MostSuggestions = 100;

	internal static readonly Talk None = new([], []);

	/// <summary>
	/// The numbers of the suggestions that wait for somebody to decide. One that is talked over waits for whoever made it, until a program has said
	/// something to that.
	/// </summary>
	public IReadOnlyList<int> Waiting => [.. Suggestions.Where(one => !one.IsWithdrawn && (AnswerTo(one) is not var (answer, at) || (answer.Says == Says.Talk && Messages.Skip(at + 1).Any(static said => said.By is null)))).Select(static one => one.Number)];

	/// <summary>Whether no program has to do anything about what somebody said last.</summary>
	public bool IsHeard => Messages.LastOrDefault() is not { By: not null } last || Heard > last.When;

	/// <summary>Whether everything that was suggested has been turned down.</summary>
	internal bool IsDeclined => Suggestions.Any(static one => !one.IsWithdrawn) && Suggestions.All(one => one.IsWithdrawn || AnswerTo(one) is (Answer { Says: Says.No }, _));

	/// <summary>Say something.</summary>
	/// <returns>It with that, or null if there is no room, or if something that it answers isn't as it was any more.</returns>
	internal Talk? Say(Message message)
	{
		if (Messages.Any(said => said.Id == message.Id))
			return this;
		var answers = new List<Answer>();
		foreach (var answer in message.Answers ?? [])
		{
			if (Suggestions.FirstOrDefault(one => one.Number == answer.Suggestion && one.Version == answer.Version && !one.IsWithdrawn) is not { } suggestion)
				return null;
			answers.Add(answer with { Asked = suggestion.Short });
		}
		return Messages.Count < MostMessages ? this with { Messages = [.. Messages, message with { Answers = answers.Count > 0 ? answers : null }] } : null;
	}

	/// <summary>Take the last word back.</summary>
	/// <param name="by">Whose it has to be.</param>
	/// <returns>It without that, or null if somebody has suggested something or a program has done something about it since, or it isn't theirs.</returns>
	internal Talk? TakeBack(string id, string? by) => Messages.LastOrDefault() is { } last && last.Id == id && last.By == by && !(Heard > last.When) && Suggestions.All(one => one.When <= last.When) ? this with { Messages = [.. Messages.SkipLast(1)] } : null;

	/// <summary>Suggest something more.</summary>
	/// <param name="make">Makes it, with the number that it gets.</param>
	/// <returns>It with that, or null if there are too many.</returns>
	internal Talk? Suggest(Func<int, Suggestion> make) => Suggestions.Count < MostSuggestions ? this with { Suggestions = [.. Suggestions, make(Suggestions.Count + 1)] } : null;

	/// <summary>Have a suggestion be another.</summary>
	/// <param name="was">The version that it was made from.</param>
	/// <returns>It with that, or null if somebody else has changed it first, or it isn't there.</returns>
	internal Talk? Change(int number, int was, Func<Suggestion, Suggestion> change)
	{
		if (Suggestions.FirstOrDefault(one => one.Number == number && one.Version == was && !one.IsWithdrawn) is not { } suggestion)
			return null;
		var changed = change(suggestion) with { Number = number, Version = was + 1 };
		return this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? changed : one)] };
	}

	/// <summary>Have nobody have to decide about a suggestion any more.</summary>
	/// <returns>It without that, or null if it isn't there.</returns>
	internal Talk? Withdraw(int number) => Suggestions.Any(one => one.Number == number && !one.IsWithdrawn) ? this with { Suggestions = [.. Suggestions.Select(one => one.Number == number ? one with { IsWithdrawn = true } : one)] } : null;

	// The last word counts
	private (Answer Answer, int At)? AnswerTo(Suggestion suggestion)
	{
		for (var at = Messages.Count - 1; at >= 0; at--)
			if (Messages[at].Answers?.FirstOrDefault(one => one.Suggestion == suggestion.Number && one.Version == suggestion.Version) is { } answer)
				return (answer, at);
		return null;
	}
}
