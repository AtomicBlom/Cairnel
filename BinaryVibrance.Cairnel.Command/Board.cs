namespace BinaryVibrance.Cairnel.Command;

/// <summary>Where every bug report and group stood when the server was asked, and what each of them waits for.</summary>
internal sealed record Board(IReadOnlyList<Report> Reports, IReadOnlyList<Group> Groups, IReadOnlyList<Question> Questions)
{
	private const string ToAnswer = "to answer";
	private const string ToSort = "to sort";
	private const string ToTry = "to try";
	private const string NotRight = "not right yet";

	public static async Task<Board> Of(Server server) => new(await server.Get<List<Report>>("bugs"), (await server.Get<List<Group>>("groups")).ConvertAll(static group => group with { Text = group.Text.ReplaceLineEndings("\n") }), await server.Get<List<Question>>("questions"));

	public IEnumerable<Group> GroupsOf(int report) => Groups.Where(group => group.Closed is null && GroupText.ReportsOf(group.Text).Contains(report));

	/// <summary>The questions that a report led to and that aren't settled yet, so that it waits for them.</summary>
	public IEnumerable<Question> QuestionsOf(int report) => Questions.Where(question => question.Closed is null && question.Reports?.Contains(report) is true);

	/// <summary>Whether a question can only be answered once a group is in the game, so that the group can't wait for it.</summary>
	public static bool IsAfter(Question question, string group) => question.Pieces?.Contains(group) is true;

	/// <summary>In a few words, how far a report is.</summary>
	public string PlaceOf(Report report) =>
		report.Closed is not null ? "closed"
		: report.SameAs is { } first ? $"as {first}"
		: Suggestion.IsToAnswer(report.IsHeard, report.Suggestions) ? ToAnswer
		: GroupsOf(report.Number).ToList() is { Count: > 0 } groups ? IsNotRight(report) && groups.TrueForAll(static group => GroupText.Is(group.Text, "fixed")) ? NotRight : $"in {string.Join(", ", groups.Select(static group => group.Name))}"
		: QuestionsOf(report.Number).ToList() is { Count: > 0 } questions ? $"waits for {string.Join(", ", questions.Select(static question => question.Number))}"
		: report.Sorting?.IsToDiscuss is true ? "to discuss"
		: report.Suggestions?.Any(static one => one.IsWaiting) is true ? "suggested"
		: report is { IsPlayers: true, IsVouchedFor: false } ? report.Evidence is { Count: > 0 } ? "tried" : ToTry
		: ToSort;

	/// <summary>Whether it waits for a program to do something about it, and not for anybody else.</summary>
	public bool IsToSort(Report report) => PlaceOf(report) is ToAnswer or ToSort or ToTry or NotRight;

	/// <summary>Why nobody can begin on a group or be done with it, or null if nothing stands in the way.</summary>
	public string? HindranceOf(Group group) =>
		Unheard(new Topic(group))
		?? (group.Suggestions?.FirstOrDefault(static one => one.IsWaiting) is { } open ? $"Whoever runs the game has to say first what they want of {group.Name}/{open.Number}." : null)
		?? GroupText.ReportsOf(group.Text).Where(number => !GroupText.IsHalf(group.Text, number)).SelectMany(QuestionsOf).Where(question => !IsAfter(question, group.Name)).Select(static question => $"It waits for question {question.Number} to be settled: {Telling.Flat(question.Title)}").FirstOrDefault();

	/// <summary>That somebody has said something that no program has done anything about, if they have.</summary>
	public static string? Unheard(Topic topic) => topic.IsHeard is false
		? $"Somebody has said something about {topic.Name} that nobody has done anything about. Read it with `cairnel {(topic.Group is not null ? "group" : topic.Report is not null ? "report" : "question")} {topic.Name}`, and once something has come of it: cairnel heard {topic.Name} {topic.Thread?.Count ?? 0}"
		: null;

	/// <summary>Whether somebody has said that what was done about it isn't right, and nothing was shown since.</summary>
	public static bool IsNotRight(Report report) => report is { Objections.Count: > 0, Fix: null };
}
