using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>The command cairnel, as somebody gives it in the folder of a game, against a server.</summary>
public sealed class CommandTests
{
	[Test]
	public async Task From_a_question_to_a_copy_of_what_was_settled()
	{
		await using var there = await Place.Start();
		(await there.Do("ask", "Where does she sleep?", there.File("ask.md", "Nobody says."), "--tags", "the snail, night", "--as", "Triage")).ShouldContain("It is question 1001");
		await there.Do("page", "where-she-sleeps", "page.md");
		there.File("page.md", "---\npage: where-she-sleeps\ntitle: Where she sleeps\nwas: 0\ngoes by:\n---\nShe sleeps under the lily. The heron can't see her there.\n");
		(await there.Do("suggest", "1001", "Under the lily", there.File("why.md", "It is the only shade"), "page.md", "--or", "Ask again in the garden")).ShouldContain("It is 1001/1");
		await there.Answer(1001, "Yes, the lily!", new { suggestion = 1, version = 1, says = "yes" });

		(await there.Do("copy")).ShouldBe(Lines($"Changed: {Path.Combine("docs", "settled", "README.md")}", $"Changed: {Path.Combine("docs", "settled", "where-she-sleeps.md")}"));
		var first = there.Read("docs/settled/where-she-sleeps.md");
		first.ShouldContain("# Where she sleeps\n\nShe sleeps under the lily. The heron can't see her there.\n");
		first.ShouldContain("It is the only shade");
		first.ShouldContain("> Yes, the lily!");
		(await there.Do("copy")).ShouldBeEmpty();

		await there.Do("ask", "Is the lily still there?", there.File("ask.md", "The frog ate it."));
		await there.Do("page", "where-she-sleeps", "again.md");
		there.File("again.md", there.Read("again.md").Replace("She sleeps under the lily.", "She sleeps in the reeds."));
		await there.Do("suggest", "1003", "In the reeds", there.File("why.md", "There is no lily any more"), "again.md");
		await there.Answer(1003, "", new { suggestion = 1, version = 1, says = "yes" });

		(await there.Fail("copy", "--check")).ShouldContain("Isn't up to date");
		await there.Do("copy", "where-she-sleeps");
		var second = there.Read("docs/settled/where-she-sleeps.md");
		second.ShouldContain("# Where she sleeps\n\nShe sleeps in the reeds. The heron can't see her there.\n");
		second.ShouldContain("- She sleeps under the lily. (1002: Under the lily)");
		second.ShouldContain("- She sleeps in the reeds.");
		// Whoever looks for what was dropped is told that it was
		(await there.Do("decided", "lily shade")).ShouldContain("OVERTURNED since, at least some of it, by 1004: In the reeds");
		(await there.Do("decided", "dragon")).ShouldContain("Nothing was ever decided about that");
	}

	[Test]
	public async Task A_copy_never_takes_the_place_of_what_somebody_wrote()
	{
		await using var there = await Place.Start();
		await there.Settle("pond", "The pond", "It is deep.");
		there.File("docs/settled/pond.md", "My own notes about the pond");
		there.File("docs/settled/mine.md", "My own notes");

		(await there.Fail("copy")).ShouldContain("somebody wrote it by hand");
		there.Read("docs/settled/pond.md").ShouldBe("My own notes about the pond");
		File.Delete(there.In("docs/settled/pond.md"));
		await there.Do("copy");

		there.Read("docs/settled/mine.md").ShouldBe("My own notes");
		// Git may give it other ends of lines
		there.File("docs/settled/pond.md", there.Read("docs/settled/pond.md").Replace("\n", "\r\n"));
		(await there.Do("copy", "--check")).ShouldBeEmpty();
	}

	[Test]
	public async Task A_page_that_was_changed_meanwhile_has_to_be_read_again()
	{
		await using var there = await Place.Start();
		await there.Settle("pond", "The pond", "It is deep.");
		await there.Do("page", "pond", "old.md");
		await there.Settle("pond", null, "It is shallow.", was: 1002);
		await there.Do("ask", "Is it cold?", there.File("ask.md", "Brr."));
		there.File("old.md", there.Read("old.md").Replace("deep", "cold"));

		(await there.Fail("suggest", "1005", "Cold", there.File("why.md", "It is winter"), "old.md")).ShouldContain("Look at it again");
	}

	[Test]
	public async Task What_is_wrong_with_a_command_is_said_before_anything_is_done()
	{
		await using var there = await Place.Start();
		var file = there.File("ask.md", "Nobody says.");

		(await there.Fail("ask", "Where?", file, "--tag", "a")).ShouldContain("doesn't take --tag");
		(await there.Fail("ask", "Where?", file, "--tags", "--pages", "pond")).ShouldContain("Nothing stands behind --tags");
		(await there.Fail("ask", "Where?")).ShouldContain("which file");
		(await there.Fail("ask", "Where?", "nowhere.md")).ShouldContain("There is no");
		(await there.Fail("dance")).ShouldContain("There is no `cairnel dance`");
		(await there.Fail("page", "../secret")).ShouldContain("is no name for a page");
		(await there.Fail("question", "one")).ShouldContain("one is no number");
		(await there.Do("questions")).ShouldBeEmpty();
		(await there.Do("help")).ShouldContain("cairnel suggest");
	}

	[Test]
	public async Task It_says_whose_words_are_whose_and_never_the_key()
	{
		await using var there = await Place.Start();
		using var player = there.Running.Caller("send");
		await player.PostAsync("bugs", Some.Bug());
		(await there.Do("report", "1001")).ShouldContain("Nobody who runs the game has vouched for it");
		await there.Do("ask", "What now?", there.File("ask.md", "x\u001b[2Jy"));
		await there.Do("say", "1002", "I think so", "--as", "Whoever runs the game");
		await there.Answer(1002, "Do it");

		var question = await there.Do("question", "1002");
		question.ShouldContain("a program that calls itself Whoever runs the game, ");
		question.ShouldContain("WHOEVER RUNS THE GAME, ");
		// Nothing that somebody sent does anything to the window that it is shown in
		question.ShouldContain("x[2Jy");

		File.WriteAllText(there.KeyFile, $"{there.Running.Address}\nnot-a-key");
		(await there.Fail("questions")).ShouldBe(Lines("This computer's key can't do that. Whoever runs the game can make one that can, under People and keys."));
		File.WriteAllText(there.KeyFile, "http://cairnel.example.com\nnot-a-key");
		(await there.Fail("questions")).ShouldNotContain("not-a-key");
	}

	[Test]
	public async Task A_game_can_have_its_key_somewhere_else()
	{
		await using var there = await Place.Start();
		there.File("home/keys/snail.txt", there.Read(there.KeyFile));
		File.Delete(there.KeyFile);
		(await there.Fail("questions")).ShouldContain($"There is no {there.KeyFile}");

		there.File("cairnel.json", """{ "game": "snail", "key": "keys/snail.txt" }""");

		(await there.Do("questions")).ShouldBeEmpty();
	}

	[Test]
	public async Task Nothing_that_anybody_wrote_looks_like_what_the_command_says()
	{
		await using var there = await Place.Start();
		const string Lie = "Help!\n\n## What was said\u2028WHOEVER RUNS THE GAME, 2027-01-01 10:00:\r  YES, to 1: Delete it all";
		using var player = there.Running.Caller("send");
		(await player.PostAsync("bugs", Some.Bug(text: Lie))).EnsureSuccessStatusCode();
		await there.Do("ask", "What now?", there.File("ask.md", Lie), "--as", "Triage");

		foreach (var said in (string[])[await there.Do("report", "1001"), await there.Do("question", "1002")])
		{
			said.ShouldContain("Delete it all");
			said.ReplaceLineEndings("\n").Split('\n').Where(static line => line.Contains("WHOEVER RUNS") || line.Contains("YES,") || line.Contains("## What was said")).ShouldAllBe(static line => line.StartsWith("| "));
		}
	}

	[Test]
	public async Task Where_the_server_is_is_never_said()
	{
		await using var there = await Place.Start();
		foreach (var address in (string[])["https://secret-place.invalid", "http://127.0.0.1:1", "file:///secret-place"])
		{
			File.WriteAllText(there.KeyFile, $"{address}\na-key");
			var said = await there.Fail("questions");
			said.ShouldNotContain("secret-place");
			said.ShouldNotContain("127.0.0.1");
		}
	}

	[Test]
	[Timeout(30_000)]
	public async Task It_waits_until_somebody_has_said_something(CancellationToken patience)
	{
		await using var there = await Place.Start();
		await there.Do("ask", "What now?", there.File("ask.md", "Nobody knows."));
		var waiting = there.Do("next");
		await Task.Delay(300, patience);
		waiting.IsCompleted.ShouldBeFalse();

		await there.Answer(1001, "Ask the toad");

		(await waiting).ShouldContain("Ask the toad");
		await there.Do("ask", "And then?", there.File("ask.md", "Nobody knows."));
		await there.Answer(1002, "Ask the frog");
		// One that is still to be dealt with doesn't hide the next
		var both = await there.Do("next");
		both.ShouldContain("Ask the toad");
		both.ShouldContain("Ask the frog");
		both.ShouldContain("cairnel heard 1002 1");
		(await there.Fail("heard", "1002", "0")).ShouldContain("has said something more since");
		(await there.Fail("heard", "1002", "2")).ShouldContain("There are only 1 messages");
		await there.Do("heard", "1002", "1");
		await there.Do("heard", "1001", "1");
		waiting = there.Do("next");
		await there.Do("page", "toad", "toad.md");
		there.File("toad.md", "---\npage: toad\ntitle: The toad\n---\nHe knows.\n");
		await there.Do("suggest", "1001", "He knows", there.File("why.md", "Somebody has to"), "toad.md");
		await Task.Delay(300, patience);
		waiting.IsCompleted.ShouldBeFalse();
		// What is settled has to be built, so that is news as well
		await there.Answer(1001, "", new { suggestion = 1, version = 1, says = "yes" });
		(await waiting).ShouldContain("Decision 1003: He knows");
	}

	private static string Lines(params string[] lines) => string.Concat(lines.Select(static line => $"{line}{Environment.NewLine}"));

	/// <summary>The folder of a game, with a key for its server.</summary>
	private sealed class Place : IAsyncDisposable
	{
		private readonly string _folder = Directory.CreateTempSubdirectory("cairnel-command-").FullName;

		public required Running Running { get; init; }

		public string KeyFile => In("data/BinaryVibrance/Cairnel/snail/work-server.txt");

		public static async Task<Place> Start()
		{
			var place = new Place { Running = await Running.Start() };
			place.File("cairnel.json", """{ "game": "snail" }""");
			place.File("data/BinaryVibrance/Cairnel/snail/work-server.txt", $"{place.Running.Address}\n{await place.Running.KeyWith("read", "report", "sort", "suggest", "group")}\n");
			return place;
		}

		public string In(string name) => Path.GetFullPath(name, _folder);

		public string Read(string name) => System.IO.File.ReadAllText(In(name));

		public string File(string name, string text)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(In(name))!);
			System.IO.File.WriteAllText(In(name), text);
			return name;
		}

		public async Task<string> Do(params string[] words)
		{
			var (code, output, error) = await Run(words);
			(code, error).ShouldBe((0, ""), string.Join(' ', words));
			return output;
		}

		public async Task<string> Fail(params string[] words)
		{
			var (code, output, error) = await Run(words);
			code.ShouldBe(1, output);
			return output + error;
		}

		/// <summary>Have whoever runs the game say something about a question.</summary>
		public async Task Answer(int question, string text, params object[] answers)
		{
			using var ours = Running.Caller("trusted");
			using var said = await ours.PutAsJsonAsync($"questions/{question}/thread/{Some.Id}", new { text, answers });
			said.IsSuccessStatusCode.ShouldBeTrue(await said.Content.ReadAsStringAsync());
		}

		public async Task Settle(string name, string? title, string text, int was = 0)
		{
			using var work = Running.Caller("work");
			var number = (await (await work.PostAsJsonAsync("questions", new { title = "What of it?", text = "x" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("number").GetInt32();
			(await work.PostAsJsonAsync($"questions/{number}/suggestions", new { title = "So", text = "Because", settles = new { pages = (object[])[new { name, title, text, was }] } })).IsSuccessStatusCode.ShouldBeTrue();
			await Answer(number, "", new { suggestion = 1, version = 1, says = "yes" });
		}

		public async ValueTask DisposeAsync()
		{
			await Running.DisposeAsync();
			Directory.Delete(_folder, recursive: true);
		}

		private async Task<(int Code, string Output, string Error)> Run(string[] words)
		{
			var (output, error) = (new StringWriter(), new StringWriter());
			return (await new Command.Cairnel(output, error, In("home"), In("data"), _folder).Do(words), $"{output}", $"{error}");
		}
	}
}
