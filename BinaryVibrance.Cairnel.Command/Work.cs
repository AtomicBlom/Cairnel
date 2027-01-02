namespace BinaryVibrance.Cairnel.Command;

/// <summary>What whoever sorts bug reports and whoever fixes them do about those, and about the groups that they are fixed in.</summary>
/// <param name="building">What hands the groups out.</param>
/// <param name="commitOf">The commit that somebody means by something, such as HEAD.</param>
internal sealed class Work(Server server, Telling telling, Building building, Func<string, string> commitOf)
{
	private const int MostTries = 5;

	public async Task List(string words)
	{
		var board = await Board.Of(server);
		var reports = board.Reports.Where(one => words.Length > 0 ? IsAbout(one, words) : one.Closed is null).ToList();
		var groups = board.Groups.Where(one => words.Length > 0 && Telling.IsAbout(words, one.Name, one.Text)).ToList();
		foreach (var report in reports)
			telling.Line(report, board.PlaceOf(report));
		groups.ForEach(telling.Line);
		if (words.Length > 0 && reports.Count + groups.Count == 0)
			telling.Say("Nobody has reported anything about that.");
	}

	/// <param name="into">Where the files go that came with them, or null to leave those where they are.</param>
	public async Task Show(IEnumerable<int> numbers, string? into)
	{
		var board = await Board.Of(server);
		foreach (var number in numbers)
			await Show(await server.Find<Report>($"bugs/{number}") ?? throw new Trouble($"There is no report {number}."), board, into);
	}

	public async Task ListGroups()
	{
		var pieces = await building.Pieces();
		foreach (var group in (await Board.Of(server)).Groups)
		{
			telling.Line(group);
			if (pieces.FirstOrDefault(piece => piece.Name == group.Name) is { Waits: not null } its && !its.Is(GroupText.Gathering))
				telling.Waits(its);
		}
	}

	public async Task ShowGroup(string name) => telling.Whole(await GroupOf(name));

	/// <summary>Show everything that waits for whoever sorts.</summary>
	/// <returns>Whether there was anything.</returns>
	public async Task<bool> ShowNews()
	{
		var board = await Board.Of(server);
		var (reports, groups) = (board.Reports.Where(board.IsToSort).ToList(), board.Groups.Where(static group => Suggestion.IsToAnswer(group.IsHeard, group.Suggestions) || GroupText.Is(group.Text, "fixed")).ToList());
		foreach (var report in reports)
			await Show(report, board, into: null);
		groups.ForEach(telling.Whole);
		return reports.Count + groups.Count > 0;
	}

	/// <param name="note">What is known about it, or null to leave that as it is.</param>
	public async Task Tag(int number, IReadOnlyList<string> tags, string? note)
	{
		// The server takes any sorting for an answer to what was said, and then nobody would be shown that again
		if (Board.Unheard(new Topic(await server.Find<Report>($"bugs/{number}") ?? throw new Trouble($"There is no report {number}."))) is { } unheard)
			throw new Trouble(unheard);
		await server.Do(HttpMethod.Patch, $"bugs/{number}/sorting", new { tags, note });
		telling.Say($"{number} is about {string.Join(", ", tags)}.");
	}

	public async Task Join(int number, int other)
	{
		// From then on only the other counts, so nobody would look at what this one is in
		if ((await Board.Of(server)).GroupsOf(number).FirstOrDefault() is { } group)
			throw new Trouble($"{number} is in {group.Name}. If {other} is the same, say so of that one: cairnel same {other} {number}");
		var joined = await server.Ask<Report>(HttpMethod.Put, $"bugs/{number}/same-as/{other}");
		telling.Say($"{number} goes with {joined.SameAs} from now on.");
	}

	public async Task Part(int number)
	{
		await server.Do(HttpMethod.Delete, $"bugs/{number}/same-as");
		telling.Say($"{number} stands by itself again.");
	}

	public async Task Try(int number, string outcome, string text, IReadOnlyList<string> files)
	{
		if (outcome is not ("seen" or "notSeen" or "unclear"))
			throw new Trouble($"What came of it is seen, notSeen or unclear, and not {outcome}.");
		await server.Show(number, new { outcome, text, version = commitOf("HEAD") }, files);
		telling.Say($"{number} says what came of trying it.");
	}

	/// <summary>Show how a report is since it was put right.</summary>
	public async Task Mend(int number, string text, IReadOnlyList<string> files)
	{
		if ((await Board.Of(server)).GroupsOf(number).FirstOrDefault(static group => GroupText.Is(group.Text, "taken")) is not { } group)
			throw new Trouble($"{number} is in no group that somebody has taken.");
		await server.Show(number, new { outcome = "fixed", text, version = commitOf("HEAD") }, files);
		await Change(group.Name, its => GroupText.AndThen(its.Text, $"{GroupText.Item(number, isHalf: false)}: {Indented(text)}"));
		telling.Say($"{number} is mended, and {group.Name} says how.");
	}

	/// <summary>Show a part of a plan as it is since it was built.</summary>
	/// <param name="pictures">The files of some pictures of it.</param>
	public async Task Mend(string part, string text, IReadOnlyList<string> pictures)
	{
		var those = (await Board.Of(server)).Groups.Where(group => GroupText.Is(group.Text, "taken") && GroupText.PartsOf(group.Text).Contains(part)).ToList();
		var here = (await building.Pieces()).Where(building.IsHere).Select(static piece => piece.Name).ToList();
		var group = (those.Count > 1 ? those.FirstOrDefault(one => here.Contains(one.Name)) : those.FirstOrDefault()) ?? throw new Trouble($"{part} is in no group that somebody has taken{(those.Count > 1 ? " here" : "")}.");
		var shown = new List<string>();
		foreach (var picture in pictures)
			shown.Add($"\n\n  {await Pictures.Send(server, Path.GetFileNameWithoutExtension(picture), new FileInfo(picture))}");
		await Change(group.Name, its => GroupText.AndThen(its.Text, $"{GroupText.Item(part)}: {Indented(text)}{string.Concat(shown)}"));
		telling.Say($"{group.Name} says what is different about {part}.");
	}

	/// <summary>Put reports and parts of plans in a group, which is begun if there is none by that name.</summary>
	/// <param name="parts">The parts of plans that it is to build.</param>
	/// <param name="isHalf">Whether the rest of the reports waits for something else.</param>
	/// <param name="lines">What else it says of what it waits for, by what each line begins with. What isn't there stays as it is.</param>
	public async Task Gather(string name, IReadOnlyList<int> numbers, IReadOnlyList<string> parts, bool isHalf, IReadOnlyDictionary<string, IReadOnlyList<string>> lines)
	{
		var board = await Board.Of(server);
		var reports = numbers.Select(number => board.Reports.FirstOrDefault(one => one.Number == number) ?? throw new Trouble($"There is no report {number}.")).ToList();
		foreach (var report in reports)
		{
			if (report.Closed is not null)
				throw new Trouble($"{report.Number} is closed.");
			if (report.SameAs is { } first)
				throw new Trouble($"{report.Number} is the same as {first}, so that is what goes in a group.");
			// The server wouldn't take it either, and doesn't know what there is to do instead
			if (!report.IsVouchedFor)
				throw new Trouble($"Whoever runs the game hasn't said yet that {report.Number} is to be dealt with. Until they have, nothing is changed for it. {(report is { IsPlayers: true, Evidence: null or { Count: 0 } } ? $"Try it, and say what came of that: cairnel tried {report.Number}" : $"Say what you would do: cairnel suggest {report.Number}")}");
			if (!isHalf && board.QuestionsOf(report.Number).FirstOrDefault(one => !Board.IsAfter(one, name)) is { } question)
				throw new Trouble($"{report.Number} waits for question {question.Number} to be settled. If half of it can be fixed without that, say so with --half.");
			if (!isHalf && report.Suggestions?.FirstOrDefault(static one => one is { IsOpen: true, Answer: null } or { IsWaiting: true }) is { } open)
				throw new Trouble($"Whoever runs the game hasn't said yet what they want of {report.Number}/{open.Number}. If the rest can be fixed without that, say so with --half.");
		}
		// It would have all that was said about the other
		if (board.Groups.All(group => group.Name != name) && await server.Find<Group>($"groups/{Topic.NameOf(name)}") is { Closed: not null })
			throw new Trouble($"{name} is what one was called that was closed a while ago. Call this one something else.");
		await Change(name, group =>
		{
			if (group.Text.Length == 0 && numbers.Count == 0 && parts.Count == 0)
				throw new Trouble($"There is no group {name}. To begin one, say which report or which part of a plan is in it.");
			var text = group.Text.Length > 0 ? group.Text : GroupText.New(name, isPlanned: numbers.Count == 0);
			// Whoever builds it may find out themselves that it has to come after something else
			if ((numbers.Count > 0 || parts.Count > 0 || !GroupText.Is(text, "taken")) && !GroupText.Is(text, GroupText.Gathering) && !GroupText.Is(text, GroupText.Ready))
				throw new Trouble($"{name} is {GroupText.StateOf(text)}, so whoever is on it wouldn't see another. Begin a new group.");
			var there = GroupText.ReportsOf(text);
			var added = reports.Where(report => !there.Contains(report.Number)).Select(report => (report.Number, $"{GroupText.Item(report.Number, isHalf)}{Telling.Quoted(report)}")).ToList();
			var (builds, more) = (GroupText.PartsOf(text), parts.Except(GroupText.PartsOf(text)).ToList());
			text = GroupText.With(text, added);
			if (more.Count > 0)
				text = GroupText.WithNames(text, "Parts", [.. builds, .. more]);
			foreach (var (line, values) in lines)
				text = GroupText.WithNames(text, line, values);
			// What was added has to be looked at too, so whoever waits for it waits a little longer
			return added.Count + more.Count > 0 && GroupText.Is(text, GroupText.Ready) ? GroupText.WithState(text, GroupText.Since(DateTime.UtcNow)) : text;
		}, isNew: true);
		// This is what came of what was said about them
		foreach (var report in reports.Where(static report => report.IsHeard is false || report.Sorting?.IsToDiscuss is true))
			await server.Do(HttpMethod.Patch, $"bugs/{report.Number}/sorting", new { isToDiscuss = isHalf ? (bool?)null : false });
		var has = numbers.Select(static number => $"{number}").Concat(parts).ToList();
		telling.Say(has.Count > 0 ? $"{name} has {string.Join(", ", has)}. Get it in a file with `cairnel group {name} <file>`, and write in there {(numbers.Count > 0 ? "what is wrong" : "what to do, if the plan doesn't say all of it")}." : $"{name} says so now.");
		await building.SayWaits(name);
	}

	/// <summary>Say that whoever builds a piece has finished with something that only one may change at a time, and goes on with the rest.</summary>
	public async Task Free(string name, string thing)
	{
		await Change(name, group => GroupText.AloneOf(group.Text) is var alone && alone.Contains(thing, StringComparer.OrdinalIgnoreCase)
			? GroupText.WithNames(group.Text, "Alone", [.. alone.Where(one => !one.Equals(thing, StringComparison.OrdinalIgnoreCase))]) : throw new Trouble($"{name} doesn't say that only it may change {thing}."));
		telling.Say($"Others can change {thing} now.");
	}

	public async Task Open(string name, string path)
	{
		if (File.Exists(path))
			throw new Trouble($"{path} is there already.");
		var group = await GroupOf(name);
		await File.WriteAllTextAsync(path, new GroupFile(group.Name, group.Version, group.Text).ToString());
		telling.Say($"{path} has it. Write in there, and then say `cairnel write {path}`, or `cairnel ready {name} {path}` if it can be fixed.");
	}

	/// <summary>Have a group say what somebody wrote in a file.</summary>
	public async Task Write(string path)
	{
		var file = await Pictures.ReadGroup(server, path);
		await Replace(file, static text => text);
		telling.Say($"{file.Name} says so now.");
	}

	/// <summary>Have somebody fix a group.</summary>
	/// <param name="path">The file that says what is wrong, or null if the group says so already.</param>
	/// <param name="isNow">Whether it can be taken at once, and goes before the others.</param>
	public async Task Ready(string name, string? path, bool isNow)
	{
		var (board, file) = (await Board.Of(server), path is null ? null : await Pictures.ReadGroup(server, path));
		if (file is not null && file.Name != name)
			throw new Trouble($"{path} is about {file.Name}.");
		if (board.HindranceOf(await GroupOf(name)) is { } hindrance)
			throw new Trouble(hindrance);
		// What is wrong and how to check it is in the plan then, unless there is something else to it
		var parts = GroupText.PartsOf(file?.Text ?? (await GroupOf(name)).Text);
		var shared = board.Groups.Where(group => group.Name != name).SelectMany(group => GroupText.PartsOf(group.Text).Intersect(parts).Select(part => (part, group.Name))).FirstOrDefault();
		var state = isNow ? GroupText.ReadyNow : GroupText.Since(DateTime.UtcNow);
		await (file is null ? Change(name, group => MadeReady(group.Text)) : Replace(file, MadeReady));
		telling.Say($"{name} is {(isNow ? "ready, and goes before the others" : "ready, and can be taken in a few minutes, as more may still belong to it")}.");
		await building.SayWaits(name);

		string MadeReady(string text)
		{
			if (!GroupText.Is(text, GroupText.Gathering) && !GroupText.Is(text, GroupText.Ready))
				throw new Trouble($"{name} is {GroupText.StateOf(text)}.");
			if ((parts.Count == 0 || GroupText.ReportsOf(text).Count > 0) && (GroupText.Part(text, GroupText.Wrong).Length == 0 || GroupText.Part(text, GroupText.Check).Length == 0))
				throw new Trouble($"{name} doesn't say what is wrong or how to check it yet, and whoever fixes it knows nothing else.");
			if (shared.Name is not null && GroupText.Part(text, GroupText.ToDo).Length == 0)
				throw new Trouble($"{shared.Name} builds some of {shared.part} as well, so {name} has to say what of it there is to do here, below \"## {GroupText.ToDo}\".");
			return GroupText.WithState(text, state);
		}
	}

	public async Task Fixed(string name, string commit)
	{
		var group = await GroupOf(name);
		if (!GroupText.Is(group.Text, "taken"))
			throw new Trouble($"{name} is {GroupText.StateOf(group.Text)}, and nobody has taken it.");
		var reports = (await server.Get<List<Report>>("bugs")).FindAll(report => GroupText.ReportsOf(group.Text).Contains(report.Number));
		if (reports.Where(static report => report.Fix is null).Select(static report => report.Number).ToList() is { Count: > 0 } unshown)
			throw new Trouble($"Nobody can see yet what is different about {string.Join(", ", unshown)}. Show it: cairnel mended {unshown[0]}");
		if (GroupText.PartsOf(group.Text).FirstOrDefault(part => !GroupText.IsShown(group.Text, part)) is { } missing)
			throw new Trouble($"Nobody can see yet what is different about {missing}. Show it: cairnel mended {missing}");
		if (!GroupText.IsAnswered(group.Text))
			throw new Trouble($"{name} was sent back, and nothing was shown since. Show what is different now: cairnel mended {(reports.Count > 0 ? $"{reports[0].Number}" : GroupText.PartsOf(group.Text).FirstOrDefault())}");
		await Move(name, "taken", $"fixed in {commitOf(commit)}");
	}

	public async Task Back(string name, string why)
	{
		if (Board.Unheard(new Topic(await GroupOf(name))) is { } unheard)
			throw new Trouble(unheard);
		await Change(name, group => GroupText.Is(group.Text, "fixed") || GroupText.Is(group.Text, "taken") ? GroupText.Back(group.Text, why) : throw new Trouble($"{name} is {GroupText.StateOf(group.Text)}, so there is nothing to send back."));
		telling.Say($"{name} can be taken again.");
	}

	/// <summary>Close a group that was fixed and checked, and what is in it.</summary>
	public async Task Finish(string name)
	{
		var (board, group) = (await Board.Of(server), await GroupOf(name));
		if (!GroupText.Is(group.Text, "fixed"))
			throw new Trouble($"{name} is {GroupText.StateOf(group.Text)}, and has to be fixed first.");
		if (board.HindranceOf(group) is { } hindrance)
			throw new Trouble(hindrance);
		if (board.Reports.FirstOrDefault(report => GroupText.ReportsOf(group.Text).Contains(report.Number) && report.Closed is null && Board.IsNotRight(report)) is { } wrong)
			throw new Trouble($"{wrong.Number} isn't right yet, as somebody said. Send the group back with what they said: cairnel back {name}");
		await Close(group, $"{name}, {GroupText.StateOf(group.Text)}", board);
		await SayUnbuilt(group, board);
	}

	/// <summary>Close something that there is nothing to do about.</summary>
	public async Task Close(Topic topic, string why)
	{
		if (why.Length == 0)
			throw new Trouble("It has to say why.");
		if (topic.Question is null && Board.Unheard(topic) is { } unheard)
			throw new Trouble(unheard);
		if (topic.Group is { } group)
		{
			if (!GroupText.Is(group.Text, GroupText.Gathering) && !GroupText.Is(group.Text, GroupText.Ready))
				throw new Trouble($"{group.Name} is {GroupText.StateOf(group.Text)}. Once it is fixed and checked: cairnel done {group.Name}");
			await Close(group, why, await Board.Of(server));
			return;
		}
		if (topic.Report is { } report)
		{
			var board = await Board.Of(server);
			if (board.GroupsOf(report.Number).FirstOrDefault() is { } holding)
				throw new Trouble($"{report.Number} is in {holding.Name}, and is closed with that.");
			if (board.QuestionsOf(report.Number).FirstOrDefault() is { } question)
				throw new Trouble($"{report.Number} waits for question {question.Number} to be settled.");
		}
		await server.Do(HttpMethod.Put, $"{topic.Path}/closed", new { text = why });
		telling.Say($"{topic.Name} is closed.");
	}

	/// <summary>Say that something has come of what was said, up to some message.</summary>
	public async Task Hear(Topic topic, int messages)
	{
		var thread = topic.Thread ?? [];
		if (messages > thread.Count)
			throw new Trouble($"There are only {thread.Count} messages about it now. Read them again.");
		var last = messages > 0 ? thread[messages - 1].Id : "";
		if (topic.Question is not null)
			await server.Do(HttpMethod.Patch, topic.Path, new { heard = last });
		else if (messages < thread.Count)
			throw new Trouble("Somebody has said something more since. Read that first.");
		else if (topic.Report is not null)
			await server.Do(HttpMethod.Patch, $"{topic.Path}/sorting", new { });
		else
			await Change(topic.Name, static group => group.Text, heard: last);
		telling.Say($"Nobody is shown what was said about {topic.Name} any more.");
	}

	private async Task Show(Report report, Board board, string? into)
	{
		telling.Whole(report, board.PlaceOf(report), [.. board.Reports.Where(one => one.SameAs == report.Number)], [.. board.Questions.Where(question => question.Reports?.Contains(report.Number) is true)]);
		if (into is null)
			return;
		if (report.Files is not { Count: > 0 } && report.Evidence?.Any(static one => one.Files is { Count: > 0 }) is not true)
		{
			telling.Say($"{report.Number} has no files.");
			return;
		}
		Directory.CreateDirectory(into);
		await Fetch(report.Files, $"bugs/{report.Number}/files", $"{report.Number}");
		foreach (var (evidence, index) in (report.Evidence ?? []).Select(static (one, index) => (one, index + 1)))
			await Fetch(evidence.Files, $"bugs/{report.Number}/evidence/{index}/files", $"{report.Number}-{evidence.Finding.Outcome}-{index}");

		async Task Fetch(IReadOnlyList<BugFile>? files, string from, string name)
		{
			foreach (var (file, index) in (files ?? []).Select(static (one, index) => (one, index + 1)))
			{
				// Whoever sent it made up what it is called, so it only gets to say what kind of file it is
				var path = Path.Combine(into, $"{name}-{index}{KindOf(file.Name)}");
				await server.Save($"{from}/{index}", path);
				telling.Say($"Saved: {path}");
			}
		}
	}

	private static string KindOf(string name) => Path.GetExtension(name).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp" or ".mp4" or ".webm" or ".mp3" or ".ogg" or ".wav" or ".flac" or ".m4a" or ".json" or ".txt" or ".md" ? Path.GetExtension(name).ToLowerInvariant() : ".bin";

	// That a part is in the game is for somebody to say who knows that nothing of it is missing
	private async Task SayUnbuilt(Group group, Board board)
	{
		foreach (var part in GroupText.PartsOf(group.Text))
		{
			if ((await Plan.With(server, part)).Part is not { Step: Step.Agreed or Step.Asked })
				continue;
			var others = board.Groups.Where(other => other.Name != group.Name && GroupText.PartsOf(other.Text).Contains(part)).Select(static other => other.Name).ToList();
			var left = (await server.Get<List<Decision>>("decisions")).Where(one => one is { Built: null, IsSlip: false } && one.Pages.Any(edit => edit.Name == part)).Select(static one => one.Number).ToList();
			if (others.Count > 0)
				telling.Say($"{string.Join(" and ", others)} still {(others.Count == 1 ? "builds" : "build")} some of {part}.");
			else if (left.Count > 0)
				telling.Say($"If all of {part} is in the game now, say so of {string.Join(" and ", left)}: cairnel built {left[0]} <commit>");
		}
	}

	private async Task Move(string name, string from, string to)
	{
		await Change(name, group => GroupText.Is(group.Text, from) ? GroupText.WithState(group.Text, to) : throw new Trouble($"{name} is {GroupText.StateOf(group.Text)}."));
		telling.Say($"{name} is {to}.");
	}

	private async Task Close(Group group, string why, Board board)
	{
		await server.Do(HttpMethod.Put, $"groups/{group.Name}/closed?was={group.Version}", new { text = why });
		foreach (var report in GroupText.ReportsOf(group.Text).Select(number => board.Reports.FirstOrDefault(one => one.Number == number)).OfType<Report>().Where(static report => report.Closed is null))
		{
			if (GroupText.IsHalf(group.Text, report.Number) || board.GroupsOf(report.Number).FirstOrDefault(other => other.Name != group.Name) is not null || board.QuestionsOf(report.Number).Any())
				telling.Say($"{report.Number} stays, as there is more to it.");
			else
				await server.Do(HttpMethod.Put, $"bugs/{report.Number}/closed", new { text = why });
		}
		telling.Say($"{group.Name} is closed.");
	}

	private async Task Replace(GroupFile file, Func<string, string> change)
	{
		var was = await GroupOf(file.Name);
		if (was.Version != file.Was || await server.Put(file.Name, file.Was, change(GroupText.Rewritten(file.Text, was.Text)), null) is null)
			throw new Trouble($"{file.Name} has changed since. Get it again with `cairnel group {file.Name} <file>`, and write there what you have here.");
	}

	// Somebody else may be writing in it as well, and then it is done again to what they made of it
	private async Task Change(string name, Func<Group, string> change, bool isNew = false, string? heard = null)
	{
		for (var tries = 0; tries < MostTries; tries++)
		{
			var group = isNew && await server.Find<Group>($"groups/{Topic.NameOf(name)}") is null ? new Group(name, 0, "", null, null, null, null, null, null) : await GroupOf(name);
			if (await server.Put(name, group.Version, change(group), heard) is not null)
				return;
		}
		throw new Trouble($"Others keep on changing {name}. Nothing was done.");
	}

	private async Task<Group> GroupOf(string name)
	{
		var group = await server.Find<Group>($"groups/{Topic.NameOf(name)}") ?? throw new Trouble($"There is no group {name}.");
		return group with { Text = group.Text.ReplaceLineEndings("\n") };
	}

	private static bool IsAbout(Report report, string words) => Telling.IsAbout(words, [$"{report.Number}", report.Bug.AllText, report.Bug.Piece, report.Sorting?.Note, string.Join(' ', report.Sorting?.Tags ?? []), report.Closed?.Why, .. (report.Evidence ?? []).Select(static one => one.Finding.Text), .. (report.Suggestions ?? []).SelectMany(static one => new[] { one.Title, one.Text, one.Answer?.Text }), .. (report.Thread ?? []).Select(static one => one.Text)]);

	private static string Indented(string text) => text.ReplaceLineEndings("\n").Trim().Replace("\n", "\n  ", StringComparison.Ordinal);
}
