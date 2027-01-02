using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>What the command does, each by its first word.</summary>
/// <param name="home">The home folder of whoever uses this computer.</param>
/// <param name="data">Where their programs keep what belongs to them on this computer, as their keys do.</param>
/// <param name="folder">Where the command was given, in the folder of a project.</param>
/// <param name="version">Which version it is, if it is to take itself for another.</param>
public sealed class Cairnel(TextWriter output, TextWriter error, string home, string data, string folder, Version? version = null)
{
	private const string Help = """
		What there is to settle:
		cairnel questions [words]           each that is open, or with words each that was ever asked about them
		cairnel question <number ...>       all of it: what is known, what is suggested, what was said, and what was decided
		cairnel ask <title> <file>          ask something. The file says in Markdown what is known about it
		                                    (--tags a,b  --reports 1001,1002  --pages the-pond  --until 2027-02-01  --after 1010,dam-art
		                                    for questions that have to be settled before it, and groups that have to be in the game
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
		cairnel next [questions|reports]    wait until there is something that waits for a program, show all of that, and end: what somebody
		                                    has said or settled, reports that nobody has sorted, and groups that are to be checked
		                                    (--no-wait to end at once if there is nothing)
		cairnel heard <number> <messages>   something has come of what was said, such as a report of what is to be built, and you had read
		                                    that many messages. Saying or suggesting something says that by itself
		What is settled:
		cairnel settled                     every page, and whether what it rests on has changed since
		cairnel page <name> [file]          what one says, or put it in a file to be changed. One that there isn't is begun there
		                                    (--suggested for what is being suggested for a part of a plan, and not what was agreed)
		cairnel decided <words>             look here before you suggest anything: every decision about some words, why it was made,
		                                    what it overturned, and whether it has been overturned itself
		cairnel decision <number ...>       all of it
		cairnel unbuilt                     what is settled and isn't in the game yet
		cairnel built <number> <how>        it is in the game now, such as by which commit (--not if it isn't after all)
		cairnel holds <name>                a page still holds, now that what it rests on has changed
		cairnel copy [name ...]             write what is settled into the game's own repository, or only some pages of it
		                                    (--check to write nothing, and fail if it isn't up to date)
		What is planned, which is too big to be settled at once:
		cairnel plans                       each, and how far its parts are
		cairnel plan <name>                 what it is for, and what was agreed about each of its parts
		cairnel plan <name> <title> <file>  begin one, or change that. The file says in Markdown what it is for
		                                    (--parts the-dam,the-heron to have them in another order, or fewer of them.
		                                    --close "<what came of it>" once all of it is in the game, --again if there is more to do)
		cairnel part <plan>/<part> <title>  add a part that is still to be written
		cairnel part <plan>/<part> <title> <file> <why> [page ...]
		                                    have whoever runs the game say yes to a part. The file says in Markdown what it would be, and
		                                    how to tell that it is right, below a heading with those words. If that is being asked already,
		                                    this is a better one, and if it was agreed already, `cairnel page` has to have begun the file.
		                                    Each page is one of what is settled that changes along with it
		                                    (--title "<what a yes comes to>"  --goes-by the-pond,the-flood/the-dam  --or "<another way>")
		Pictures: ![what it shows](pond.png) in any file of Markdown sends the picture along that is beside the file, or in a folder there.
		cairnel picture <picture> <file>    put one in a file that a text has as ![what it shows](picture:...)
		Bug reports:
		cairnel reports [words]             each that is open and how far it is, or with words every one about them. Look here before you
		                                    report something, or sort what somebody else did
		cairnel report <number ...>         all of it (--into <folder> to have its pictures and other files there as well)
		cairnel lodge <what is wrong> [file ...]  report something that you found yourself, with pictures or films of it
		                                    (--asked if whoever runs the game asked you for it, --recommended if nothing is wrong but
		                                    you would have it different, and --where <piece> for where on the map it is)
		For whoever sorts them, who can suggest, withdraw, say, close and hear of something about a report or a group as well. What is
		suggested for those has one file, in Markdown, and no pages. Each thing that a report leaves open is a suggestion of its own:
		                                    (--asks "<the question that it answers>"  --quote "<words of that report>", as they are, for what
		                                    it is about  --after 1,2 if nobody can answer it before there is a yes to those)
		cairnel tag <number> <tags>         what it is about, with commas between them (--note <file> for what is known about it)
		cairnel same <number> <other>       it is about the same thing as the other, which stands for both (--not if it isn't after all)
		cairnel tried <number> <seen|notSeen|unclear> <what you did and saw> [file ...]
		                                    what came of trying what somebody reported
		cairnel groups                      the work that there is to do, how far each of it is, and what it waits for
		cairnel group <name> <number or plan/part ...>
		                                    put reports in one, or parts of plans that it is to build. It is begun if there is none by
		                                    that name (--half if the rest of those reports waits for something else
		                                    --after dam-art,1010 for groups that have to be in the game first, and questions to be settled
		                                    --needs blender,gpu for what a computer has to have for it, as `cairnel has` says
		                                    --alone heron.blend for what nobody else may change meanwhile. Each of these three says all of
		                                    it, and "nothing" if there is none any more)
		cairnel group <name> [file]         all of it, or put it in a file to write in what is wrong, what to do and how to check it
		cairnel write <file>                have the group say what you wrote there
		cairnel ready <name> [file]         the same, and it can be fixed, in a few minutes if nothing more is added (--now for at once)
		cairnel back <name> <why>           it isn't right yet, so it is to be fixed again
		cairnel done <name>                 it was checked, so the group and its reports are closed
		For whoever fixes and builds:
		cairnel has [thing ...]             say once what this computer has that not every computer does, such as blender, and that it has
		                                    nothing else ("nothing" for that. Without any, what each computer has. --forget <computer>)
		cairnel take [name]                 begin on a group, or wait until there is one to begin on that this computer can do. What is
		                                    urgent comes first, and then what the most others wait for (--no-wait to end at once)
		cairnel news [name]                 what has come since that you have to know, and then you have read it. Ask before you merge.
		                                    Nothing is fixed while there is something that you haven't read
		cairnel tell <name> <words>         tell whoever builds that group, or takes it later
		                                    (--everybody instead of the name for everybody who builds something now, and --for-now for
		                                    everybody until `cairnel over <number>` takes it back)
		cairnel over <number>               something that you said doesn't go any more
		cairnel free <name> <thing>         you have finished with something that only you could change, and go on with the rest
		cairnel log                         what happened last (--plan the-flood  --group dam-art  --on <computer>)
		cairnel mended <number> <what is different now, and how you know> <file ...>
		                                    show a report as it is in the commit that you are on (--nothing-to-show if that can't be seen
		                                    or heard, and then say why)
		cairnel mended <plan>/<part> <what is different now, and how you know> <picture ...>
		                                    the same for a part of a plan
		cairnel fixed <name> <commit>       all of a group is mended, and somebody else can check it

		cairnel.json, in the game's repository, says which game it is: { "game": "snail-post" }. It can also say where the copy goes, as
		"copy", and which file below your home folder has the server's address and your key, as "key". Without that it is
		BinaryVibrance/Cairnel/<game>/work-server.txt, in %LOCALAPPDATA% on Windows and in ~/.local/share on Linux. --key <file>
		names another. Whoever suggests or says something is called what --as says.
		""";

	private const string Nothing = "nothing";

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
			using var server = Server.In(key is not null ? PathOf(key) : project.Key is { } other ? Path.GetFullPath(other, home) : Path.Combine(data, "BinaryVibrance", "Cairnel", project.Game, "work-server.txt"), project.Game, new Release(version ?? typeof(Cairnel).Assembly.GetName().Version!), error);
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
		var building = new Building(server, _telling, folder);
		var work = new Work(server, _telling, building, Commit);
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
				var what = ChangeFrom(said) with { Title = said.Next("what is to be settled"), Text = await Read(server, said.Next("which file says what is known about it")), As = who };
				said.End();
				var question = await server.Ask<Question>(HttpMethod.Post, "questions", what);
				_telling.Say($"It is question {question.Number}.");
				break;
			}
			case "change":
			{
				var what = ChangeFrom(said) with { Title = said.Option("--title"), Text = said.Option("--text") is { } text ? await Read(server, text) : null };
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
				var (name, suggestion) = OneOf(said.Next("which suggestion, such as 1011/2"));
				said.End();
				await server.Do(HttpMethod.Delete, $"{(await Topic.Of(server, name)).Path}/suggestions/{suggestion ?? throw new Trouble("It has to say which suggestion, such as 1011/2.")}");
				break;
			}
			case "say":
			{
				var (name, suggestion) = OneOf(said.Next("which question, report or group"));
				var topic = await Topic.Of(server, name);
				await server.Do(HttpMethod.Put, $"{topic.Path}/thread/{Guid.NewGuid():N}", new { text = said.Rest(), @as = who, suggestion, version = suggestion is { } of ? topic.SuggestionOf(of).Version : (int?)null });
				break;
			}
			case "close":
				await work.Close(await Topic.Of(server, said.Next("which question, report or group")), said.Rest());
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
				var (name, messages) = (said.Next("which question, report or group"), said.NextNumber("how many messages you have read, which showing it ends with"));
				said.End();
				await work.Hear(await Topic.Of(server, name), messages);
				break;
			}
			case "next":
			{
				var (isOnce, about) = (said.Has("--no-wait"), said.Left > 0 ? said.Next("about what") : null);
				said.End();
				if (about is not (null or "questions" or "reports"))
					throw new Trouble($"It waits for questions, for reports or for both, and not for {about}.");
				await WaitOr(isOnce, () =>
				{
					_telling.Say("There is nothing to do.");
					return Task.CompletedTask;
				}, server, news => news is not ("settled" or "plan" or "log") && (news == "question" ? about != "reports" : about != "questions"), async () =>
				{
					var unheard = about == "reports" ? [] : (await server.Get<List<Question>>("questions")).FindAll(static one => Suggestion.IsToAnswer(one.IsHeard, one.Suggestions));
					if (unheard.Count > 0)
						await ShowQuestions(server, unheard.ConvertAll(static one => one.Number));
					return (about != "questions" && await work.ShowNews()) || unheard.Count > 0;
				});
				break;
			}
			case "settled":
				said.End();
				foreach (var page in await server.Get<List<SettledPage>>("settled"))
					_telling.Say($"{page.Name,-30} {page.Title}{(page.ToCheck is { } changed ? $"  (does it still hold? What it rests on was changed by {string.Join(", ", changed)})" : "")}");
				break;
			case "page":
			{
				var (isSuggested, name, file) = (said.Has("--suggested"), said.Next("which page"), said.Left > 0 ? said.Next("which file") : null);
				said.End();
				await ShowPage(server, name, file, isSuggested);
				break;
			}
			case "plans":
				said.End();
				foreach (var plan in await server.Get<List<Plan>>("plans"))
					_telling.Line(plan);
				break;
			case "plan":
				await Plan(said, server, who);
				break;
			case "part":
				await Part(said, server, who);
				break;
			case "picture":
			{
				var (hash, file) = (said.Next("which picture, as the text has it").Replace("picture:", ""), PathOf(said.Next("which file it is to be in")));
				said.End();
				if (hash.Length != 64 || !hash.All(char.IsAsciiHexDigitLower))
					throw new Trouble($"{hash} is no picture. A text has one as picture: with 64 letters and digits behind it.");
				await server.Save($"pictures/{hash}", file);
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
				var name = said.Next("which page");
				said.End();
				if ((await PageIn(server, name)).Page?.ToCheck is { Count: > 0 } changed)
					await server.Do(HttpMethod.Put, $"{(name.Split('/') is [var plan, var part] ? $"plans/{plan}/parts/{part}" : $"settled/{name}")}/checked", new { until = changed[^1] });
				break;
			}
			case "copy":
				return await WriteCopy(said, server, project);
			case "reports":
				await work.List(said.Rest());
				break;
			case "report":
			{
				var into = said.Option("--into");
				await work.Show(Numbers(said), into is null ? null : PathOf(into));
				break;
			}
			case "tag":
			{
				var (note, number, tags) = (said.Option("--note"), said.NextNumber("which report"), said.Rest().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
				await work.Tag(number, tags.Length > 0 ? tags : throw new Trouble("It has to say what the report is about."), note is null ? null : await Read(server, note));
				break;
			}
			case "same":
			{
				var (isNot, number) = (said.Has("--not"), said.NextNumber("which report"));
				var other = isNot ? 0 : said.NextNumber("which one it is the same as");
				said.End();
				await (isNot ? work.Part(number) : work.Join(number, other));
				break;
			}
			case "tried":
				await work.Try(said.NextNumber("which report"), said.Next("what came of it: seen, notSeen or unclear"), said.Next("what you did and saw"), Files(said));
				break;
			case "mended":
			{
				var (isNothing, part) = (said.Has("--nothing-to-show"), said.IsNumberNext ? null : said.Next("which report, or which part of a plan"));
				var (number, what, files) = (part is null ? said.NextNumber("which report") : 0, said.Next("what is different now"), Files(said));
				if (files.Count == 0 && !isNothing)
					throw new Trouble("Show it, with a picture, a film or a sound. If it can't be seen or heard, say why, and add --nothing-to-show.");
				await (part is null ? work.Mend(number, what, files) : work.Mend(part, what, files));
				break;
			}
			case "groups":
				said.End();
				await work.ListGroups();
				break;
			case "group":
				await Group(said, work);
				break;
			case "write":
			{
				var file = PathOf(said.Next("which file"));
				said.End();
				await work.Write(file);
				break;
			}
			case "ready":
			{
				var (isNow, name, file) = (said.Has("--now"), said.Next("which group"), said.Left > 0 ? PathOf(said.Next("which file")) : null);
				said.End();
				await work.Ready(name, file, isNow);
				break;
			}
			case "take":
			{
				var (isOnce, name) = (said.Has("--no-wait"), said.Left > 0 ? said.Next("which group") : null);
				said.End();
				// One that was only just made ready can be taken a while later, and nothing is said of that
				await (name is null ? WaitOr(isOnce, building.SayWhyNone, server, static _ => true, building.TakeFirst) : building.Take(name));
				break;
			}
			case "has":
			{
				var forget = said.Option("--forget");
				var things = new List<string>();
				while (said.Left > 0)
					things.AddRange(said.Next("what this computer has").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
				await (forget is not null ? building.Forget(forget) : things.Count == 0 ? building.ListComputers() : building.Have(NamesIn(things)));
				break;
			}
			case "tell":
			{
				var (isForNow, isForAll) = (said.Has("--for-now"), said.Has("--everybody"));
				var name = isForNow || isForAll ? null : said.Next("which group, or --everybody");
				await building.Tell(name, isForNow, said.Left > 0 ? said.Rest() : throw new Trouble("It has to say what they are to know."));
				break;
			}
			case "over":
			{
				var number = said.NextNumber("which one, as `cairnel log` says");
				said.End();
				await building.End(number);
				break;
			}
			case "news":
			{
				var name = said.Left > 0 ? said.Next("which group") : null;
				said.End();
				await building.News(name);
				break;
			}
			case "log":
			{
				var (plan, name, computer) = (said.Option("--plan"), said.Option("--group"), said.Option("--on"));
				said.End();
				await building.ListLog(plan, name, computer);
				break;
			}
			case "free":
			{
				var (name, thing) = (said.Next("which group"), said.Rest());
				await work.Free(name, thing.Length > 0 ? thing : throw new Trouble("It has to say what you have finished with."));
				break;
			}
			case "fixed":
			{
				var (name, commit) = (said.Next("which group"), said.Next("in which commit"));
				said.End();
				await work.Fixed(name, commit);
				break;
			}
			case "back":
				await work.Back(said.Next("which group"), said.Left > 0 ? said.Rest() : throw new Trouble("It has to say what is still wrong."));
				break;
			case "done":
			{
				var name = said.Next("which group");
				said.End();
				await work.Finish(name);
				break;
			}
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
		foreach (var question in all.Values.Where(one => words.Length > 0 ? Telling.IsAbout(words, [$"{one.Number}", one.Title, one.Text, string.Join(' ', one.Tags ?? []), .. (one.Suggestions ?? []).Select(static its => $"{its.Title} {its.Text}"), .. (one.Thread ?? []).Select(static its => its.Text)]) : one.Closed is null)
			.OrderByDescending(one => all.Values.Count(other => other.Closed is null && other.After?.Contains(one.Number) is true)).ThenBy(static one => one.Number))
			_telling.Title(question, all);
	}

	private async Task ShowQuestions(Server server, IReadOnlyList<int> numbers)
	{
		var (all, decisions) = (await QuestionsIn(server), await server.Get<List<Decision>>("decisions"));
		foreach (var number in numbers)
			_telling.Whole(await server.Find<Question>($"questions/{number}") ?? throw new Trouble($"There is no question {number}."), all, decisions);
	}

	/// <summary>Every question, each with only those pieces of work to wait for that aren't in the game yet.</summary>
	private static async Task<Dictionary<int, Question>> QuestionsIn(Server server)
	{
		var all = await server.Get<List<Question>>("questions");
		if (!all.Exists(static one => one is { Pieces: not null, Closed: null }))
			return all.ToDictionary(static one => one.Number);
		var open = (await Board.Of(server)).Groups.Where(static group => group.Closed is null && !GroupText.Is(group.Text, "fixed")).Select(static group => group.Name).ToHashSet();
		return all.ToDictionary(static one => one.Number, one => one with { Pieces = one.Pieces?.Where(open.Contains).ToList() });
	}

	private async Task Suggest(Said said, Server server, string? who)
	{
		var (isSlip, on) = (said.Has("--slip"), DayFrom(said, "--on"));
		var (asks, quote, after) = (said.Option("--asks"), said.Option("--quote"), said.Numbers("--after"));
		var (name, suggestion) = OneOf(said.Next("which question, report or group"));
		var title = said.Next("what is suggested, in a line");
		var topic = await Topic.Of(server, name);
		if (topic.Question is null && (isSlip || on is not null))
			throw new Trouble("Only what is suggested for a question settles anything, so only that can be a slip of the pen or from another day.");
		if (quote is not null && topic.Report is null)
			throw new Trouble("Only a report has words to quote. For a question, `cairnel change` says which words of its reports it came from.");
		if (topic.Report is { SameAs: { } first })
			throw new Trouble($"{name} is the same as {first}, so suggest it for that.");
		// Their yes would say that it is to be dealt with as well, so they have to see first what it is
		if (topic.Report is { IsPlayers: true, IsVouchedFor: false, Evidence: null or { Count: 0 } })
			throw new Trouble($"A player sent {name}, and nobody has tried it. Say first what came of that: cairnel tried {name}");
		var main = topic.Question is null ? (Why: await Read(server, OnlyOne(said.Until("--or"))), Pages: null) : await SettlingFrom(server, said.Until("--or")) ?? throw new Trouble("It has to say why in one file, and what would be settled in another for each page. `cairnel page` begins those.");
		var (others, otherSettles) = (new List<string>(), new Dictionary<string, object>());
		while (said.Option("--or") is { } other)
		{
			others.Add(other);
			var files = said.Until("--or");
			if (topic.Question is null && files.Count > 0)
				throw new Trouble($"{files[0]} can't stand behind --or, as another way has files of its own only for a question.");
			if (await SettlingFrom(server, files) is { } its)
				otherSettles.Add(other, new { why = its.Why, pages = its.Pages, isSlip, on });
		}
		said.End();
		var path = $"{topic.Path}/suggestions";
		var was = suggestion is { } of ? topic.SuggestionOf(of) : null;
		// A better one still answers the same, unless it says something else
		var what = new { title, text = main.Why, @as = who, version = was?.Version, others = others.Count > 0 ? others : null, settles = main.Pages is null ? null : new { pages = main.Pages, isSlip, on }, otherSettles = otherSettles.Count > 0 ? otherSettles : null, asks = asks ?? was?.Asks, quote = quote ?? was?.Quote, after = after ?? was?.After };
		var made = await server.Ask<Suggestion>(was is null ? HttpMethod.Post : HttpMethod.Put, was is null ? path : $"{path}/{was.Number}", what);
		_telling.Say($"It is {name}/{made.Number}, and {(made is { IsWaiting: false, After: { } before } ? $"is asked once there is a yes to {string.Join(" and ", before)}" : "waits for whoever runs the game")}.");
	}

	private static string OnlyOne(List<string> files) => files is [var file] ? file : throw new Trouble("It has to say in one file what would be done and why, and pages are only for a question.");

	// Numbers put reports in it, and anything else is a file to have it in
	private async Task Group(Said said, Work work)
	{
		var (isHalf, lines) = (said.Has("--half"), new Dictionary<string, IReadOnlyList<string>>());
		foreach (var (option, line) in ((string, string)[])[("--after", "After"), ("--needs", "Needs"), ("--alone", "Alone")])
			if (said.Options(option) is { } values)
				lines.Add(line, NamesIn(values));
		var name = said.Next("which group");
		if (said.Left == 0 && lines.Count == 0)
			await work.ShowGroup(name);
		else if (said.Left == 0 || said.IsNumberNext || said.IsPartNext)
		{
			var (numbers, parts) = (new List<int>(), new List<string>());
			while (said.Left > 0)
			{
				if (said.IsPartNext)
					parts.Add(said.Next("which part"));
				else
					numbers.Add(said.NextNumber("which report, or which part of a plan"));
			}
			await work.Gather(name, numbers, parts, isHalf, lines);
		}
		else if (lines.Count > 0)
			throw new Trouble("Either it says what it waits for, or it is put in a file.");
		else
		{
			var file = PathOf(said.Next("which file"));
			said.End();
			await work.Open(name, file);
		}
	}

	// The first file says why, and each of the others is a page
	private async Task<(string Why, IReadOnlyList<PageFile>? Pages)?> SettlingFrom(Server server, List<string> files) => files.Count switch
	{
		0 => null,
		1 => throw new Trouble($"{files[0]} says why, and behind it has to stand a file for each page that it changes."),
		_ => (await Read(server, files[0]), await PagesIn(server, files.Skip(1))),
	};

	private async Task<IReadOnlyList<PageFile>> PagesIn(Server server, IEnumerable<string> files)
	{
		List<PageFile> pages = [];
		foreach (var file in files)
			pages.Add(await Pictures.ReadPage(server, PathOf(file)));
		return pages;
	}

	private async Task Plan(Said said, Server server, string? who)
	{
		var (order, why, isOpen, name) = (said.Options("--parts"), said.Option("--close"), said.Has("--again"), said.Next("which plan"));
		var planning = new Planning(server, _telling);
		if (why is not null || isOpen)
		{
			said.End();
			await planning.Close(name, isOpen ? null : why);
			return;
		}
		if (said.Left == 0 && order is null)
		{
			_telling.Whole(await Command.Plan.Of(server, name));
			return;
		}
		var (title, file) = (said.Left > 0 ? said.Next("what it is called") : null, said.Left > 0 ? said.Next("which file says what it is for") : null);
		said.End();
		await planning.Write(name, title, file is null ? null : await Read(server, file), order, who);
	}

	private async Task Part(Said said, Server server, string? who)
	{
		var (comesTo, goesBy, others) = (said.Option("--title"), said.Options("--goes-by"), new List<string>());
		while (said.Option("--or") is { } other)
			others.Add(other);
		var (name, title) = (said.Next("which part, such as the-flood/the-dam"), said.Next("what it is called"));
		var planning = new Planning(server, _telling);
		if (said.Left == 0)
		{
			if (comesTo is not null || goesBy is not null || others.Count > 0)
				throw new Trouble("It has to say in a file what the part would be, and in another why.");
			await planning.Name(name, title, who);
			return;
		}
		var (path, why) = (PathOf(said.Next("which file says what it would be")), said.Next("which file says why"));
		List<string> files = [];
		while (said.Left > 0)
			files.Add(said.Next("which page"));
		// One that was begun by `cairnel page` says what it was made from
		var its = PageFile.IsIn(path) ? await Pictures.ReadPage(server, path) : PageFile.New(name) with { GoesBy = null, Text = await Read(server, path) };
		if (its.Name != name)
			throw new Trouble($"{path} is about {its.Name}.");
		await planning.Suggest(its with { GoesBy = goesBy ?? its.GoesBy }, title, comesTo, await Read(server, why), await PagesIn(server, files), others, who);
	}

	/// <param name="isOnce">Whether to try it only now.</param>
	/// <param name="sayWhyNot">Say why it couldn't be done then.</param>
	private static async Task WaitOr(bool isOnce, Func<Task> sayWhyNot, Server server, Func<string, bool> matters, Func<Task<bool>> tryIt)
	{
		if (!isOnce)
			await Wait(server, matters, tryIt);
		else if (!await tryIt())
			await sayWhyNot();
	}

	/// <summary>Wait until something could be done.</summary>
	/// <param name="matters">Whether some news can make a difference.</param>
	/// <param name="tryIt">Do it, if it can be done by now.</param>
	private static async Task Wait(Server server, Func<string, bool> matters, Func<Task<bool>> tryIt)
	{
		while (true)
		{
			try
			{
				// Something can have come before the line was up, so it looks once it is. What is there already needs no waiting
				var isUp = false;
				await foreach (var news in server.News())
				{
					if (isUp && !matters(news))
						continue;
					isUp = true;
					if (await tryIt())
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

	/// <param name="isSuggested">Whether it is what is being suggested for a part of a plan that is wanted, and not what was agreed.</param>
	private async Task ShowPage(Server server, string name, string? file, bool isSuggested)
	{
		var (page, part) = await PageIn(server, name);
		var its = page is null ? PageFile.New(name) with { Title = part?.Title ?? "" } : PageFile.Of(page);
		if (isSuggested)
		{
			var edit = (await new Planning(server, _telling).Find(part)).Suggestion?.Settles?.Pages.First(edit => edit.Name == name) ?? throw new Trouble($"Nothing is being suggested for {name}.");
			its = its with { Was = edit.Was, Title = edit.Title ?? its.Title, GoesBy = edit.GoesBy ?? its.GoesBy, Text = edit.Text };
		}
		if (file is null)
		{
			if (page is null && !isSuggested)
				throw new Trouble(part is null ? $"Nothing is settled under {name}." : $"Nothing has been agreed about {name}.");
			_telling.Say($"# {its.Title}\n\n{its.Text}\n");
			if (its.GoesBy is { Count: > 0 } others)
				_telling.Say($"It rests on {string.Join(", ", others)}.");
			if (page is null || isSuggested)
				return;
			if (page.ToCheck is { } changed)
				_telling.Say($"What it rests on was changed by {string.Join(", ", changed)}. If it still holds, say so with `cairnel holds {name}`, and if not, ask about it.");
			_telling.Say($"Decided by {string.Join(", ", page.Parts.Select(static one => one.Decision).Distinct())}.");
			return;
		}
		var path = PathOf(file);
		if (File.Exists(path))
			throw new Trouble($"{path} is there already.");
		await File.WriteAllTextAsync(path, its.ToString());
		_telling.Say(page is not null || isSuggested ? $"{path} has it. Change that, and then suggest it." : part is null ? $"Nothing is settled under {name} so far, so {path} begins it. Give it a title." : $"Nothing has been agreed about {name} so far, so {path} begins it.");
	}

	/// <summary>A page of what is settled, or what was agreed about a part of a plan, if anything was.</summary>
	private static async Task<(SettledPage? Page, PlanPart? Part)> PageIn(Server server, string name) => !name.Contains('/') ? (await server.Find<SettledPage>($"settled/{PageFile.NameOf(name)}"), null)
		: (await Command.Plan.With(server, name)).Part is { } part ? (part.Page, part) : throw new Trouble($"There is no part {name}. `cairnel part {name} <title>` adds it.");

	private async Task ListDecisions(Server server, string words)
	{
		var (all, questions) = (await server.Get<List<Decision>>("decisions"), await QuestionsIn(server));
		var found = all.Where(one => Telling.IsAbout(words, [$"{one.Number}", one.Title, one.Why, one.Said, questions.GetValueOrDefault(one.Question)?.Title, .. one.Pages.SelectMany(static edit => edit.Parts.Select(static part => part.Text).Append(edit.Name).Append(edit.Title))])).ToList();
		foreach (var decision in found)
			_telling.Whole(decision, all);
		// What was said no to is worth as much as what was decided
		foreach (var question in questions.Values.Where(one => one is { Closed: not null, Decisions: null } && Telling.IsAbout(words, [one.Title, one.Text, one.Closed.Why, .. (one.Suggestions ?? []).Select(static its => $"{its.Title} {its.Text}")])))
			_telling.Say($"\nAsked and not changed: question {question.Number}, {question.Title}: {question.Closed!.Why}");
		foreach (var question in questions.Values.Where(one => one.Closed is null && Telling.IsAbout(words, one.Title, one.Text)))
			_telling.Say($"\nStill open: question {question.Number}, {question.Title}");
		if (found.Count == 0)
			_telling.Say("\nNothing was ever decided about that.");
	}

	private async Task ListUnbuilt(Server server)
	{
		var (all, pages, plans) = (await server.Get<List<Decision>>("decisions"), await server.Get<List<SettledPage>>("settled"), await server.Get<List<Plan>>("plans"));
		var stands = pages.Concat(plans.SelectMany(static plan => plan.Parts).Select(static part => part.Page).OfType<SettledPage>()).SelectMany(static page => page.Parts).Select(static part => part.Decision).ToHashSet();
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
		var (text, files) = (said.Next("what is wrong"), Files(said));
		var number = await server.Lodge(new { id = $"{Guid.NewGuid():N}", version = Commit("HEAD"), made = DateTimeOffset.Now, text, @as = who, kind = isAsked ? "request" : isRecommended ? "recommendation" : "fault", piece = where }, files);
		_telling.Say($"It is report {number}, and waits for whoever runs the game.");
	}

	private string Commit(string what)
	{
		try
		{
			using var git = Process.Start(new ProcessStartInfo("git", ["rev-parse", "--verify", "--quiet", "--short=12", $"{what}^{{commit}}"]) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true });
			var commit = git?.StandardOutput.ReadToEnd().Trim();
			git?.WaitForExit();
			if (git?.ExitCode == 0 && commit is { Length: > 0 })
				return commit;
		}
		catch (Win32Exception)
		{
			// There is no git on this computer
		}
		throw new Trouble($"There is no commit {what} here, or no git repository.");
	}

	private static QuestionChange ChangeFrom(Said said)
	{
		// Both stand behind the same word, and that says all of what it comes after
		var after = said.Options("--after");
		var numbers = after?.Where(static one => one.All(char.IsAsciiDigit)).Select(static one => int.TryParse(one, out var number) ? number : throw new Trouble($"{one} is no number.")).ToList();
		return new QuestionChange(Tags: said.Options("--tags"), Reports: said.Numbers("--reports"), Pages: said.Options("--pages"), After: numbers, Until: DayFrom(said, "--until"), Quotes: QuotesFrom(said),
			Pieces: after is null ? null : [.. after.Where(static one => !one.All(char.IsAsciiDigit) && one != Nothing).Select(Topic.NameOf)]);
	}

	// The word for none at all, as an option can't stand there by itself
	private static IReadOnlyList<string> NamesIn(IReadOnlyList<string> names) => names is [Nothing] ? [] : names;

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

	private static (string Name, int? Suggestion) OneOf(string word) => word.Split('/') switch
	{
		[var name] => (name, null),
		[var name, var number] when int.TryParse(number, out var suggestion) => (name, suggestion),
		_ => throw new Trouble($"{word} is neither a question, a report or a group, such as 1011, nor a suggestion about one, such as 1011/2."),
	};

	private List<string> Files(Said said)
	{
		List<string> files = [];
		while (said.Left > 0)
			files.Add(PathOf(said.Next("which file")));
		return files.Find(static file => !File.Exists(file)) is { } missing ? throw new Trouble($"There is no {missing}.") : files;
	}

	private string PathOf(string file) => Path.GetFullPath(file, folder);

	private Task<string> Read(Server server, string file) => Pictures.Read(server, PathOf(file));

	private sealed record QuestionChange(string? Title = null, string? Text = null, IReadOnlyList<string>? Tags = null, IReadOnlyList<int>? Reports = null, IReadOnlyList<string>? Pages = null, IReadOnlyList<int>? After = null, DateOnly? Until = null, string? As = null, IReadOnlyDictionary<int, string>? Quotes = null, IReadOnlyList<string>? Pieces = null);
}
