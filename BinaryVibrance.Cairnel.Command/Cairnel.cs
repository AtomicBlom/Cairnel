using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>What the command does, each by its first word.</summary>
/// <param name="home">The home folder of whoever uses this computer.</param>
/// <param name="data">Where their programs keep what belongs to them on this computer, as their keys do.</param>
/// <param name="folder">Where the command was given, in the folder of a project.</param>
public sealed class Cairnel(TextWriter output, TextWriter error, string home, string data, string folder)
{
	private const string Help = """
		What there is to settle:
		cairnel questions [words]           each that is open, or with words each that was ever asked about them
		cairnel question <number ...>       all of it: what is known, what is suggested, what was said, and what was decided
		cairnel ask <title> <file>          ask something. The file says in Markdown what is known about it
		                                    (--tags a,b  --reports 1001,1002  --pages the-pond  --after 1010  --until 2027-02-01
		                                    --quote "1001: <words of that report>", as they are, for which of them it came from)
		cairnel change <number>             have a question say something else: --title <title>, --text <file>, or any of those above
		cairnel suggest <number> <title> <why> <page ...>
		                                    suggest how to settle it. The first file says why, in Markdown, and each of the others is a
		                                    page as it would be, which `cairnel page` began. A yes makes that change by itself
		                                    (<number>/<suggestion> to put a better one in the place of that.
		                                    --or "<another way>", at the end and as often as you like, each alone or with files of its
		                                    own as above. --on 2026-12-31 if it was settled then, and only has to be written down.
		                                    --slip if it only puts a slip of the pen right)
		cairnel withdraw <number>/<suggestion>  take back what was suggested
		cairnel say <number>[/<suggestion>] <words>  say something about it, or about one suggestion
		cairnel close <number> <why>        there is nothing to settle about it
		cairnel again <number>              there is, after all
		cairnel next                        wait until somebody has said something about a question that no program has done anything about,
		                                    show every one like that, and end. That is so once they have settled it too
		cairnel heard <number> <messages>   something has come of what was said, such as a report of what is to be built, and you had read
		                                    that many messages. Saying or suggesting something says that by itself
		What is settled:
		cairnel settled                     every page, and whether what it rests on has changed since
		cairnel page <name> [file]          what one says, or put it in a file to be changed. One that there isn't is begun there
		cairnel decided <words>             look here before you suggest anything: every decision about some words, why it was made,
		                                    what it overturned, and whether it has been overturned itself
		cairnel decision <number ...>       all of it
		cairnel unbuilt                     what is settled and isn't in the game yet
		cairnel built <number> <how>        it is in the game now, such as by which commit (--not if it isn't after all)
		cairnel holds <name>                a page still holds, now that what it rests on has changed
		cairnel copy [name ...]             write what is settled into the game's own repository, or only some pages of it
		                                    (--check to write nothing, and fail if it isn't up to date)
		Bug reports:
		cairnel reports [words]             each that is open, or with words every one about them
		cairnel report <number ...>         all of it
		cairnel lodge <what is wrong> [file ...]  report something that you found yourself, with pictures or films of it
		                                    (--asked if whoever runs the game asked you for it, --recommended if nothing is wrong but
		                                    you would have it different, and --where <piece> for where on the map it is)

		cairnel.json, in the game's repository, says which game it is: { "game": "snail-post" }. It can also say where the copy goes, as
		"copy", and which file below your home folder has the server's address and your key, as "key". Without that it is
		BinaryVibrance/Cairnel/<game>/work-server.txt, in %LOCALAPPDATA% on Windows and in ~/.local/share on Linux. --key <file>
		names another. Whoever suggests or says something is called what --as says.
		""";

	private readonly Telling _telling = new(output);

	private static async Task<int> Main(string[] args)
	{
		Console.OutputEncoding = Encoding.UTF8;
		return await new Cairnel(Console.Out, Console.Error, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), Environment.CurrentDirectory).Do(args);
	}

	/// <returns>0 if it was done.</returns>
	public async Task<int> Do(params string[] words)
	{
		var said = new Said(words);
		if (words is [] or ["help" or "--help" or "-h"])
		{
			_telling.Say(Help);
			return 0;
		}
		try
		{
			var (key, who) = (said.Option("--key"), said.Option("--as"));
			var project = Project.Of(folder);
			using var server = Server.In(key is not null ? PathOf(key) : project.Key is { } other ? Path.GetFullPath(other, home) : Path.Combine(data, "BinaryVibrance", "Cairnel", project.Game, "work-server.txt"), project.Game);
			return await Do(said, server, project, who);
		}
		catch (Trouble e)
		{
			error.WriteLine(e.Message);
		}
		catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or IOException or UnauthorizedAccessException)
		{
			error.WriteLine(e switch
			{
				HttpRequestException { StatusCode: { } status } => $"The server can't do it just now: {(int)status}.",
				HttpRequestException lost => $"The server can't be reached ({lost.HttpRequestError}).",
				OperationCanceledException => "The server didn't answer in time.",
				_ => $"That didn't work: {e.Message}",
			});
		}
		return 1;
	}

	private async Task<int> Do(Said said, Server server, Project project, string? who)
	{
		switch (said.Next("what to do"))
		{
			case "questions":
				await ListQuestions(server, said.Rest());
				break;
			case "question":
				await ShowQuestions(server, Numbers(said));
				break;
			case "ask":
			{
				var what = ChangeFrom(said) with { Title = said.Next("what is to be settled"), Text = Read(said.Next("which file says what is known about it")), As = who };
				said.End();
				var question = await server.Ask<Question>(HttpMethod.Post, "questions", what);
				_telling.Say($"It is question {question.Number}.");
				break;
			}
			case "change":
			{
				var what = ChangeFrom(said) with { Title = said.Option("--title"), Text = said.Option("--text") is { } text ? Read(text) : null };
				var number = said.NextNumber("which question");
				said.End();
				await server.Do(HttpMethod.Patch, $"questions/{number}", what);
				break;
			}
			case "suggest":
				await Suggest(said, server, who);
				break;
			case "withdraw":
			{
				var (number, suggestion) = OneOf(said.Next("which suggestion, such as 1011/2"));
				said.End();
				await server.Do(HttpMethod.Delete, $"questions/{number}/suggestions/{suggestion ?? throw new Trouble("It has to say which suggestion, such as 1011/2.")}");
				break;
			}
			case "say":
			{
				var (number, suggestion) = OneOf(said.Next("which question"));
				await server.Do(HttpMethod.Put, $"questions/{number}/thread/{Guid.NewGuid():N}", new { text = said.Rest(), @as = who, suggestion, version = suggestion is { } of ? (await server.Get<Suggestion>($"questions/{number}/suggestions/{of}")).Version : (int?)null });
				break;
			}
			case "close":
				await server.Do(HttpMethod.Put, $"questions/{said.NextNumber("which question")}/closed", new { text = said.Rest() });
				break;
			case "again":
			{
				var number = said.NextNumber("which question");
				said.End();
				await server.Do(HttpMethod.Delete, $"questions/{number}/closed");
				break;
			}
			case "heard":
			{
				var (number, messages) = (said.NextNumber("which question"), said.NextNumber("how many messages you have read, which `cairnel question` ends with"));
				said.End();
				var thread = (await server.Get<Question>($"questions/{number}")).Thread ?? [];
				if (messages > thread.Count)
					throw new Trouble($"There are only {thread.Count} messages about it now. Read them again.");
				await server.Do(HttpMethod.Patch, $"questions/{number}", new { heard = messages > 0 ? thread[messages - 1].Id : "" });
				break;
			}
			case "next":
				said.End();
				await Wait(server);
				break;
			case "settled":
				said.End();
				foreach (var page in await server.Get<List<SettledPage>>("settled"))
					_telling.Say($"{page.Name,-30} {page.Title}{(page.ToCheck is { } changed ? $"  (does it still hold? What it rests on was changed by {string.Join(", ", changed)})" : "")}");
				break;
			case "page":
			{
				var (name, file) = (said.Next("which page"), said.Left > 0 ? said.Next("which file") : null);
				said.End();
				await ShowPage(server, name, file);
				break;
			}
			case "decided":
				await ListDecisions(server, said.Left > 0 ? said.Rest() : throw new Trouble("It has to say what about."));
				break;
			case "decision":
			{
				var all = await server.Get<List<Decision>>("decisions");
				foreach (var number in Numbers(said))
					_telling.Whole(all.Find(one => one.Number == number) ?? throw new Trouble($"There is no decision {number}."), all);
				break;
			}
			case "unbuilt":
				said.End();
				await ListUnbuilt(server);
				break;
			case "built":
			{
				var (isNot, number, how) = (said.Has("--not"), said.NextNumber("which decision"), said.Rest());
				await (isNot ? server.Do(HttpMethod.Delete, $"decisions/{number}/built") : server.Do(HttpMethod.Put, $"decisions/{number}/built", new { text = how }));
				break;
			}
			case "holds":
			{
				var name = NameOf(said.Next("which page"));
				said.End();
				if ((await server.Find<SettledPage>($"settled/{name}"))?.ToCheck is { Count: > 0 } changed)
					await server.Do(HttpMethod.Put, $"settled/{name}/checked", new { until = changed[^1] });
				break;
			}
			case "copy":
				return await WriteCopy(said, server, project);
			case "reports":
			{
				var words = said.Rest();
				foreach (var report in (await server.Get<List<Report>>("bugs")).Where(one => words.Length > 0 ? IsAbout(words, $"{one.Number}", one.Bug.AllText, one.Bug.Piece, one.Sorting?.Note, string.Join(' ', one.Sorting?.Tags ?? [])) : one.Closed is null))
					_telling.Line(report);
				break;
			}
			case "report":
				foreach (var number in Numbers(said))
					_telling.Whole(await server.Find<Report>($"bugs/{number}") ?? throw new Trouble($"There is no report {number}."));
				break;
			case "lodge":
				await Lodge(said, server, who);
				break;
			case var other:
				throw new Trouble($"There is no `cairnel {other}`. `cairnel help` says what there is.");
		}
		return 0;
	}

	private async Task ListQuestions(Server server, string words)
	{
		var all = await QuestionsIn(server);
		// Those that the most wait for come first, as on the page
		foreach (var question in all.Values.Where(one => words.Length > 0 ? IsAbout(words, [$"{one.Number}", one.Title, one.Text, string.Join(' ', one.Tags ?? []), .. (one.Suggestions ?? []).Select(static its => $"{its.Title} {its.Text}"), .. (one.Thread ?? []).Select(static its => its.Text)]) : one.Closed is null)
			.OrderByDescending(one => all.Values.Count(other => other.Closed is null && other.After?.Contains(one.Number) is true)).ThenBy(static one => one.Number))
			_telling.Title(question, all);
	}

	private async Task ShowQuestions(Server server, IReadOnlyList<int> numbers)
	{
		var (all, decisions) = (await QuestionsIn(server), await server.Get<List<Decision>>("decisions"));
		foreach (var number in numbers)
			_telling.Whole(await server.Find<Question>($"questions/{number}") ?? throw new Trouble($"There is no question {number}."), all, decisions);
	}

	private static async Task<Dictionary<int, Question>> QuestionsIn(Server server) => (await server.Get<List<Question>>("questions")).ToDictionary(static one => one.Number);

	private async Task Suggest(Said said, Server server, string? who)
	{
		var (isSlip, on) = (said.Has("--slip"), DayFrom(said, "--on"));
		var (number, suggestion) = OneOf(said.Next("which question"));
		var title = said.Next("what is suggested, in a line");
		var main = SettlingFrom(said.Until("--or")) ?? throw new Trouble("It has to say why in one file, and what would be settled in another for each page. `cairnel page` begins those.");
		var (others, otherSettles) = (new List<string>(), new Dictionary<string, object>());
		while (said.Option("--or") is { } other)
		{
			others.Add(other);
			if (SettlingFrom(said.Until("--or")) is { } its)
				otherSettles.Add(other, new { why = its.Why, pages = its.Pages, isSlip, on });
		}
		said.End();
		var path = $"questions/{number}/suggestions";
		var was = suggestion is { } of ? await server.Get<Suggestion>($"{path}/{of}") : null;
		var what = new { title, text = main.Why, @as = who, version = was?.Version, others = others.Count > 0 ? others : null, settles = new { pages = main.Pages, isSlip, on }, otherSettles = otherSettles.Count > 0 ? otherSettles : null };
		var made = await server.Ask<Suggestion>(was is null ? HttpMethod.Post : HttpMethod.Put, was is null ? path : $"{path}/{was.Number}", what);
		_telling.Say($"It is {number}/{made.Number}, and waits for whoever runs the game.");
	}

	// The first file says why, and each of the others is a page
	private (string Why, IReadOnlyList<PageFile> Pages)? SettlingFrom(List<string> files) => files.Count switch
	{
		0 => null,
		1 => throw new Trouble($"{files[0]} says why, and behind it has to stand a file for each page that it changes."),
		_ => (Read(files[0]), files.Skip(1).Select(file => PageFile.Read(PathOf(file))).ToList()),
	};

	// Something can have come before the line was up, so it looks once it is. What is there already needs no waiting
	private async Task Wait(Server server)
	{
		while (true)
		{
			try
			{
				var isUp = false;
				await foreach (var news in server.News())
			{
				if (isUp && news != "question")
					continue;
				isUp = true;
				if ((await server.Get<List<Question>>("questions")).FindAll(static one => one.IsHeard is false) is not { Count: > 0 } all)
					continue;
				await ShowQuestions(server, all.ConvertAll(static one => one.Number));
				return;
			}
			}
			catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
			{
				// The server or the line to it is down for a while
			}
			await Task.Delay(TimeSpan.FromSeconds(10));
		}
	}

	private async Task ShowPage(Server server, string name, string? file)
	{
		var page = await server.Find<SettledPage>($"settled/{NameOf(name)}");
		if (file is null)
		{
			_telling.Say(page is null ? throw new Trouble($"Nothing is settled under {name}.") : $"# {page.Title}\n\n{page.Text}\n");
			if (page.GoesBy is { Count: > 0 } others)
				_telling.Say($"It rests on {string.Join(", ", others)}.");
			if (page.ToCheck is { } changed)
				_telling.Say($"What it rests on was changed by {string.Join(", ", changed)}. If it still holds, say so with `cairnel holds {name}`, and if not, ask about it.");
			_telling.Say($"Decided by {string.Join(", ", page.Parts.Select(static part => part.Decision).Distinct())}.");
			return;
		}
		var path = PathOf(file);
		if (File.Exists(path))
			throw new Trouble($"{path} is there already.");
		await File.WriteAllTextAsync(path, (page is null ? PageFile.New(name) : PageFile.Of(page)).ToString());
		_telling.Say(page is null ? $"Nothing is settled under {name} so far, so {path} begins it. Give it a title." : $"{path} has it. Change that, and then suggest it.");
	}

	private async Task ListDecisions(Server server, string words)
	{
		var (all, questions) = (await server.Get<List<Decision>>("decisions"), await QuestionsIn(server));
		var found = all.Where(one => IsAbout(words, [$"{one.Number}", one.Title, one.Why, one.Said, questions.GetValueOrDefault(one.Question)?.Title, .. one.Pages.SelectMany(static edit => edit.Parts.Select(static part => part.Text).Append(edit.Name).Append(edit.Title))])).ToList();
		foreach (var decision in found)
			_telling.Whole(decision, all);
		// What was said no to is worth as much as what was decided
		foreach (var question in questions.Values.Where(one => one is { Closed: not null, Decisions: null } && IsAbout(words, [one.Title, one.Text, one.Closed.Why, .. (one.Suggestions ?? []).Select(static its => $"{its.Title} {its.Text}")])))
			_telling.Say($"\nAsked and not changed: question {question.Number}, {question.Title}: {question.Closed!.Why}");
		foreach (var question in questions.Values.Where(one => one.Closed is null && IsAbout(words, one.Title, one.Text)))
			_telling.Say($"\nStill open: question {question.Number}, {question.Title}");
		if (found.Count == 0)
			_telling.Say("\nNothing was ever decided about that.");
	}

	private async Task ListUnbuilt(Server server)
	{
		var (all, pages) = (await server.Get<List<Decision>>("decisions"), await server.Get<List<SettledPage>>("settled"));
		var stands = pages.SelectMany(static page => page.Parts).Select(static part => part.Decision).ToHashSet();
		foreach (var one in all.Where(one => one is { Built: null, IsSlip: false } && (stands.Contains(one.Number) || !all.Exists(other => other.Overturns?.Contains(one.Number) is true))))
			_telling.Say($"{one.Number,-6} {one.Title}  ({string.Join(", ", one.Pages.Select(static edit => edit.Name))})");
	}

	private async Task<int> WriteCopy(Said said, Server server, Project project)
	{
		var isOnlyChecked = said.Has("--check");
		List<string> names = [];
		while (said.Left > 0)
			names.Add(said.Next("which page"));
		var different = await Copy.Write(server, project.Copy, names.Count > 0 ? names : null, isOnlyChecked);
		foreach (var name in different)
			_telling.Say($"{(isOnlyChecked ? "Isn't up to date" : "Changed")}: {Path.GetRelativePath(folder, Path.Combine(project.Copy, name))}");
		return isOnlyChecked && different.Count > 0 ? 1 : 0;
	}

	private async Task Lodge(Said said, Server server, string? who)
	{
		var (isAsked, isRecommended, where) = (said.Has("--asked"), said.Has("--recommended"), said.Option("--where"));
		if (isAsked && isRecommended)
			throw new Trouble("It is either asked for or recommended.");
		var text = said.Next("what is wrong");
		List<string> files = [];
		while (said.Left > 0)
			files.Add(PathOf(said.Next("which file")));
		if (files.Find(static file => !File.Exists(file)) is { } missing)
			throw new Trouble($"There is no {missing}.");
		var number = await server.Lodge(new { id = $"{Guid.NewGuid():N}", version = Commit(), made = DateTimeOffset.Now, text, @as = who, kind = isAsked ? "request" : isRecommended ? "recommendation" : "fault", piece = where }, files);
		_telling.Say($"It is report {number}, and waits for whoever runs the game.");
	}

	private string Commit()
	{
		try
		{
			using var git = Process.Start(new ProcessStartInfo("git", ["rev-parse", "--short=12", "HEAD"]) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true });
			var commit = git?.StandardOutput.ReadToEnd().Trim();
			git?.WaitForExit();
			if (git?.ExitCode == 0 && commit is { Length: > 0 })
				return commit;
		}
		catch (Win32Exception)
		{
			// There is no git on this computer
		}
		throw new Trouble("There is no git or no git repository here to say which version it was found in.");
	}

	private static QuestionChange ChangeFrom(Said said) => new(Tags: said.Options("--tags"), Reports: said.Numbers("--reports"), Pages: said.Options("--pages"), After: said.Numbers("--after"), Until: DayFrom(said, "--until"), Quotes: QuotesFrom(said));

	private static Dictionary<int, string>? QuotesFrom(Said said)
	{
		var all = new Dictionary<int, string>();
		while (said.Option("--quote") is { } quote)
			if (quote.Split(':', 2) is not [var number, var words] || !int.TryParse(number, out var report) || !all.TryAdd(report, words.Trim()))
				throw new Trouble($"{quote} has to say which report it quotes, once for each: 1001: its words.");
		return all.Count > 0 ? all : null;
	}

	private static DateOnly? DayFrom(Said said, string option) => said.Option(option) is not { } day ? null : DateOnly.TryParseExact(day, "yyyy-MM-dd", out var date) ? date : throw new Trouble($"{day} is no day such as 2027-02-01.");

	private static List<int> Numbers(Said said)
	{
		List<int> all = [said.NextNumber("which one")];
		while (said.Left > 0)
			all.Add(said.NextNumber("which one"));
		return all;
	}

	private static (int Number, int? Suggestion) OneOf(string word) => word.Split('/') is [var number, ..] parts && parts.Length < 3 && int.TryParse(number, out var question) && (parts.Length == 1 || int.TryParse(parts[1], out _))
		? (question, parts.Length == 1 ? null : int.Parse(parts[1])) : throw new Trouble($"{word} is neither a question, such as 1011, nor a suggestion, such as 1011/2.");

	private static string NameOf(string page) => page.Length > 0 && page.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-') ? page : throw new Trouble($"{page} is no name for a page. Those are made of a to z, 0 to 9 and hyphens.");

	/// <summary>Whether all of some words are in what it says.</summary>
	private static bool IsAbout(string words, params IEnumerable<string?> says) => string.Join('\n', says) is var all && words.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => all.Contains(word, StringComparison.OrdinalIgnoreCase));

	private string PathOf(string file) => Path.GetFullPath(file, folder);

	private string Read(string file) => PathOf(file) is var path && File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n").Trim() : throw new Trouble($"There is no {path}.");

	private sealed record QuestionChange(string? Title = null, string? Text = null, IReadOnlyList<string>? Tags = null, IReadOnlyList<int>? Reports = null, IReadOnlyList<string>? Pages = null, IReadOnlyList<int>? After = null, DateOnly? Until = null, string? As = null, IReadOnlyDictionary<int, string>? Quotes = null);
}
