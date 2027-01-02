namespace BinaryVibrance.Cairnel.Command;

/// <summary>Something that is talked about: a question or a bug report, which are counted together, or a group, which has a name.</summary>
/// <param name="Name">What it is called on the command line.</param>
/// <param name="Path">Where the server has it.</param>
internal sealed record Topic(string Name, string Path, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard, Question? Question = null, Report? Report = null, Group? Group = null)
{
	public Topic(Question question) : this($"{question.Number}", $"questions/{question.Number}", question.Suggestions, question.Thread, question.IsHeard, Question: question)
	{
	}

	public Topic(Report report) : this($"{report.Number}", $"bugs/{report.Number}", report.Suggestions, report.Thread, report.IsHeard, Report: report)
	{
	}

	public Topic(Group group) : this(group.Name, $"groups/{group.Name}", group.Suggestions, group.Thread, group.IsHeard, Group: group)
	{
	}

	/// <summary>The one that somebody means by a number or a name.</summary>
	public static async Task<Topic> Of(Server server, string word)
	{
		if (!int.TryParse(word, out var number))
			return new Topic(await server.Find<Group>($"groups/{NameOf(word)}") ?? throw new Trouble($"There is no group {word}."));
		if (await server.Find<Question>($"questions/{number}") is { } question)
			return new Topic(question);
		return new Topic(await server.Find<Report>($"bugs/{number}") ?? throw new Trouble($"There is neither a question nor a report {number}."));
	}

	/// <summary>A word, as long as it can be the name of a group. One with nothing but digits is a number.</summary>
	public static string NameOf(string word) => word.Any(char.IsAsciiLetterLower) && word.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-') ? word
		: throw new Trouble($"{word} is no name for a group. Those are made of a to z, 0 to 9 and hyphens, with a letter in them.");

	/// <summary>The suggestion that somebody means, as in 1011/2.</summary>
	public Suggestion SuggestionOf(int number) => Suggestions?.FirstOrDefault(one => one.Number == number) ?? throw new Trouble($"Nothing was suggested as {Name}/{number}.");
}
