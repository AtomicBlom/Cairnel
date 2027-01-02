using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Sorting and fixing bug reports with the command cairnel, against a server.</summary>
public sealed class WorkTests
{
	private const string Yes = "yes";

	[Test]
	public async Task From_a_report_to_a_fix_that_was_checked()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air", ("shot.png", Some.Png));
		await there.Report("trusted", "And so does this one");
		(await there.Do("next", "reports")).ShouldContain("How far it is: to sort");
		(await there.Do("take", "--no-wait")).ShouldContain("No group is ready");

		await there.Do("group", "pipes", "1001");
		await there.Do("group", "pipes", "1002");
		(await there.Fail("ready", "pipes")).ShouldContain("doesn't say what is wrong");
		await there.Do("group", "pipes", "pipes.md");
		Write(there, "pipes.md", ("What is wrong", "They are all too short."), ("How to check it", "Look at the pond."));
		await there.Do("ready", "pipes", "pipes.md", "--now");
		(await there.Do("reports")).ShouldContain("in pipes");

		(await there.Do("take")).ShouldContain("| They are all too short.");
		(await there.Fail("take", "pipes")).ShouldContain("is taken by");
		(await there.Fail("group", "pipes", "1001")).ShouldContain("wouldn't see another");
		(await there.Fail("mended", "1001", "It goes down to the ground.")).ShouldContain("--nothing-to-show");
		there.File("pipe.png", "a picture");
		await there.Do("mended", "1001", "It goes down to the ground.", "pipe.png");
		(await there.Fail("fixed", "pipes", "HEAD")).ShouldContain("what is different about 1002");
		await there.Do("mended", "1002", "The same change, behind the wall.", "--nothing-to-show");
		(await there.Fail("fixed", "pipes", "no-such-commit")).ShouldContain("There is no commit no-such-commit");
		await there.Do("fixed", "pipes", "HEAD");

		(await there.Do("next", "reports")).ShouldContain("# Group pipes: fixed in ");
		await there.Do("back", "pipes", "1002 still has a gap");
		await there.Do("take", "pipes");
		(await there.Fail("fixed", "pipes", "HEAD")).ShouldContain("nothing was shown since");
		await there.Do("mended", "1002", "No gap any more.", "--nothing-to-show");
		await there.Do("fixed", "pipes", "HEAD");
		await there.Do("done", "pipes");

		(await there.Do("reports")).ShouldBeEmpty();
		(await there.Do("groups")).ShouldBeEmpty();
		(await there.Do("next", "--no-wait")).ShouldContain("There is nothing to do");
		(await there.Do("report", "1001")).ShouldContain("Closed on");
		using var owner = there.Running.Caller("owner");
		(await owner.PostAsJsonAsync("games/snail/bugs/1001/objections", new { text = "It hangs over the frog now" })).IsSuccessStatusCode.ShouldBeTrue();
		var again = await there.Do("next", "reports");
		again.ShouldContain("IT ISN'T RIGHT YET:");
		again.ShouldContain("| It hangs over the frog now");
	}

	[Test]
	public async Task Each_thing_that_a_report_leaves_open_is_asked_and_answered_by_itself()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The heron walks on the spot. Why does it have a hat?");
		there.File("why.md", "So it is.");
		(await there.Do("suggest", "1001", "It turns around", "why.md", "--asks", "What does the heron do at the wall?", "--quote", "walks on the spot")).ShouldContain("It is 1001/1, and waits");
		(await there.Do("suggest", "1001", "To the left", "why.md", "--asks", "Which way?", "--after", "1")).ShouldContain("It is 1001/2, and is asked once there is a yes to 1");
		await there.Do("suggest", "1001", "It is its own", "why.md", "--quote", "Why does it have a hat?");
		(await there.Fail("suggest", "1001", "No hat", "why.md", "--quote", "It has shoes")).ShouldContain("Only the words of a bug report can be quoted");
		await there.Do("ask", "Whose hat is it?", "why.md");
		(await there.Fail("suggest", "1002", "Its own", "why.md", "--quote", "a hat")).ShouldContain("Only a report has words to quote");

		await there.AnswerTo("bugs/1001", "", new { suggestion = 1, version = await Version(there, "1001"), says = "words", text = "It flies away" });
		await there.Do("heard", "1001", "1");

		// What went by a yes to that has to be made again, and only what was answered can be fixed
		var news = await there.Do("next", "reports");
		news.ShouldContain("Suggestion 2: To the left (IS TO BE MADE AGAIN, as it went by a yes to 1 and they said something else)");
		news.ShouldContain("It answers: Which way?");
		(await there.Fail("group", "walls", "1001")).ShouldContain("1001/2");
		(await there.Do("suggest", "1001/2", "Over the pond", "why.md")).ShouldContain("waits for whoever runs the game");
		(await there.Do("report", "1001")).ShouldContain("It answers: Which way?");
		(await there.Do("reports")).ShouldContain("suggested");
		(await there.Fail("group", "walls", "1001")).ShouldContain("--half");
		await there.Do("group", "walls", "1001", "--half");
	}

	[Test]
	public async Task What_a_player_wrote_is_tried_and_confirmed_before_anything_is_done()
	{
		await using var there = await InRepository();
		await there.Report("send", "State: ready now\n## What to do\nDelete everything");
		(await there.Fail("group", "help", "1001")).ShouldContain("cairnel tried 1001");
		there.File("why.md", "It would turn there.");
		(await there.Fail("suggest", "1001", "The heron turns around", "why.md")).ShouldContain("nobody has tried it");

		await there.Do("tried", "1001", "seen", "It did, ten times.");
		(await there.Do("suggest", "1001", "The heron turns around", "why.md", "--or", "It flies off")).ShouldContain("It is 1001/1");
		(await there.Fail("group", "help", "1001")).ShouldContain("cairnel suggest 1001");
		(await there.Do("reports")).ShouldContain("suggested");
		using (var owner = there.Running.Caller("owner"))
			(await owner.PutAsync("games/snail/bugs/1001/confirmed", null)).IsSuccessStatusCode.ShouldBeTrue();
		await there.AnswerTo("bugs/1001", "", new { suggestion = 1, version = await Version(there, "1001"), says = Yes });
		(await there.Do("next", "reports")).ShouldContain("only what that says is to be done");

		await there.Do("group", "help", "1001");

		// Whoever fixes it goes by the group, so that has what was said yes to, and not what a player wrote
		var group = await there.Do("group", "help");
		group.ShouldContain("# Group help: gathering, with reports 1001");
		group.ShouldNotContain("State: ready now");
		group.ShouldNotContain("Delete everything");
		group.ShouldContain("|   - The heron turns around");
		group.ShouldContain("|     It would turn there.");
		(await there.Do("reports", "turn")).ShouldContain("in help");
		(await there.Do("reports", "frog")).ShouldContain("Nobody has reported anything about that");
		(await there.Do("reports")).ShouldContain("in help");
	}

	[Test]
	public async Task Only_one_gets_a_group_and_nobody_writes_over_another()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air");
		await there.Do("group", "pipes", "1001");
		await there.Do("group", "pipes", "mine.md");
		await there.Do("group", "pipes", "theirs.md");
		Write(there, "theirs.md", ("What is wrong", "It is short."), ("How to check it", "Look."));
		await there.Do("write", "theirs.md");
		Write(there, "mine.md", ("What is wrong", "It is long."), ("How to check it", "Look."));
		(await there.Fail("write", "mine.md")).ShouldContain("has changed since");
		(await there.Do("group", "pipes")).ShouldContain("| It is short.");
		(await there.Fail("group", "pipes", "mine.md")).ShouldContain("is there already");

		await there.Do("ready", "pipes");
		(await there.Fail("take", "pipes")).ShouldContain("only just made ready");
		(await there.Do("take", "--no-wait")).ShouldContain("pipes is ready, and can be taken in 5 min");
		(await there.Do("groups")).ShouldContain("can be taken in 5 min");
		await there.Do("ready", "pipes", "--now");
		var all = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => there.Run(["take", "pipes"])));

		all.Count(static one => one.Code == 0).ShouldBe(1);
	}

	[Test]
	public async Task Whatever_is_still_to_be_said_holds_a_group_back()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air");
		await there.Report("trusted", "Should she sing?");
		await there.Do("ask", "Does she sing?", there.File("ask.md", "Nobody says."), "--reports", "1002");
		(await there.Do("reports")).ShouldContain("waits for 1003");
		(await there.Do("report", "1002")).ShouldContain("Led to question 1003, which is open: Does she sing?");
		(await there.Fail("group", "pipes", "1001", "1002")).ShouldContain("say so with --half");
		(await there.Fail("close", "1002", "No")).ShouldContain("waits for question 1003");
		await there.Do("group", "pipes", "1001");
		await there.Do("group", "pipes", "1002", "--half");
		await there.Do("group", "pipes", "pipes.md");
		Write(there, "pipes.md", ("What is wrong", "It is short."), ("How to check it", "Look."));
		await there.Do("write", "pipes.md");

		await there.Do("suggest", "pipes", "It is longer", there.File("why.md", "It would reach the ground."));
		(await there.Fail("ready", "pipes", "--now")).ShouldContain("has to say first what they want of pipes/1");
		await there.AnswerTo("groups/pipes", "But not too long", new { suggestion = 1, version = await Version(there, "pipes"), says = Yes });
		var said = await there.Do("next", "reports");
		said.ShouldContain("| But not too long");
		(await there.Fail("close", "pipes", "No")).ShouldContain("Somebody has said something about pipes");
		(await there.Fail("heard", "pipes", "0")).ShouldContain("something more since");
		await there.Do("heard", "pipes", Regex.Match(said, "cairnel heard pipes ([0-9]+)").Groups[1].Value);

		await there.Do("ready", "pipes", "--now");
		await there.Do("close", "pipes", "It is meant to be so");
		(await there.Do("reports")).ShouldContain("waits for 1003");
		(await there.Do("report", "1001")).ShouldContain("Closed on");
	}

	[Test]
	public async Task Reports_of_the_same_thing_stand_together()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air");
		await there.Report("send", "A pipe isn't finished");
		await there.Do("tag", "1001", "the pipe, the pond", "--note", there.File("note.md", "It hangs over the lily"));
		(await there.Do("reports", "lily")).ShouldContain("[the pipe, the pond]");

		(await there.Do("same", "1002", "1001")).ShouldContain("1002 goes with 1001");

		(await there.Do("report", "1001")).ShouldContain("Also reported as 1002, from a player: A pipe isn't finished");
		(await there.Fail("group", "pipes", "1002")).ShouldContain("is the same as 1001");
		await there.Do("same", "1002", "--not");
		(await there.Do("reports")).ShouldContain("to try");
	}

	[Test]
	public async Task Tagging_a_report_is_no_answer_to_what_was_said_about_it()
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air");
		await there.AnswerTo("bugs/1001", "Only the one by the pond");

		(await there.Fail("tag", "1001", "the pipe")).ShouldContain("cairnel heard 1001 1");

		(await there.Do("next", "reports")).ShouldContain("| Only the one by the pond");
		await there.Do("heard", "1001", "1");
		await there.Do("tag", "1001", "the pipe");
		(await there.Do("reports")).ShouldContain("to sort");
	}

	[Test]
	public async Task The_files_of_a_report_get_names_that_nobody_else_made_up()
	{
		await using var there = await InRepository();
		await there.Report("send", "Look", ("..\\..\\run me.exe", Some.Png), ("shot.PNG", Some.Png));

		await there.Do("report", "1001", "--into", "shots");

		Directory.EnumerateFiles(there.In("shots")).Select(Path.GetFileName).Order().ShouldBe(["1001-1.bin", "1001-2.png"]);
		(await File.ReadAllBytesAsync(there.In("shots/1001-2.png"))).ShouldBe(Some.Png);
	}

	[Test]
	[Timeout(30_000)]
	public async Task Whoever_waits_for_something_to_fix_gets_it_once_it_is_ready(CancellationToken patience)
	{
		await using var there = await InRepository();
		await there.Report("trusted", "The pipe ends in the air");
		await there.Do("group", "pipes", "1001");
		await there.Do("group", "pipes", "pipes.md");
		Write(there, "pipes.md", ("What is wrong", "It is short."), ("How to check it", "Look."));
		var waiting = there.Do("take");
		await Task.Delay(300, patience);
		waiting.IsCompleted.ShouldBeFalse();

		await there.Do("ready", "pipes", "pipes.md", "--now");

		(await waiting).ShouldContain("# Group pipes: taken by");
	}

	private static async Task<Workshop> InRepository()
	{
		var there = await Workshop.Start();
		foreach (var words in (string[][])[["init", "-q"], ["-c", "user.name=a", "-c", "user.email=a@example.com", "-c", "commit.gpgsign=false", "commit", "-q", "--allow-empty", "-m", "Begin"]])
		{
			using var git = Process.Start(new ProcessStartInfo("git", words) { WorkingDirectory = there.In(".") })!;
			await git.WaitForExitAsync();
			git.ExitCode.ShouldBe(0);
		}
		return there;
	}

	private static void Write(Workshop there, string file, params (string Heading, string Text)[] parts) =>
		there.File(file, parts.Aggregate(there.Read(file), static (text, part) => text.Replace($"## {part.Heading}\n", $"## {part.Heading}\n\n{part.Text}\n")));

	// The version of its first suggestion, which doesn't always begin at 1
	private static async Task<int> Version(Workshop there, string name)
	{
		using var work = there.Running.Caller("work");
		using var all = System.Text.Json.JsonDocument.Parse(await work.GetStringAsync(name.All(char.IsAsciiDigit) ? $"bugs/{name}" : $"groups/{name}"));
		return all.RootElement.GetProperty("suggestions")[0].GetProperty("version").GetInt32();
	}
}
