namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Building what was planned with the command, several at a time.</summary>
public sealed class BuildingTests
{
	private static readonly byte[] Picture = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

	[Test]
	public async Task From_a_yes_to_a_part_to_both_of_its_pieces_being_in_the_game()
	{
		await using var shop = await Planned();
		await shop.Do("group", "dam-art", "the-flood/the-dam", "--needs", "blender", "--alone", "heron.blend");
		await shop.Do("group", "dam-room", "the-flood/the-dam", "--after", "dam-art");
		(await shop.Fail("ready", "dam-art")).ShouldContain("dam-room builds some of the-flood/the-dam as well");
		await Ready(shop, "dam-art", "Draw it.");
		await Ready(shop, "dam-room", "Build it.");
		(await shop.Do("take", "--no-wait")).ShouldContain("It needs blender, and no computer has said that it has that.");
		await shop.Do("has", "blender");
		(await shop.Do("has")).ShouldContain($"{Environment.MachineName}: blender");

		var art = await shop.DoIn("fox", "take");
		art.ShouldContain("# Group dam-art: taken by fox on ");
		art.ShouldContain("| The dam breaks.");
		(await shop.DoIn("otter", "take", "--no-wait")).ShouldContain("It comes after dam-art, which is being built on ");
		(await shop.Fail("take", "dam-room")).ShouldContain("It comes after dam-art");

		(await shop.Fail("fixed", "dam-art", "1a2b3c4")).ShouldContain("cairnel mended the-flood/the-dam");
		await File.WriteAllBytesAsync(shop.In("dam.png"), Picture);
		await shop.Do("mended", "the-flood/the-dam", "It is drawn.", "dam.png");
		(await shop.Do("group", "dam-art")).ShouldContain("![dam](picture:");
		await shop.Do("free", "dam-art", "Heron.blend");
		(await shop.Fail("free", "dam-art", "heron.blend")).ShouldContain("doesn't say that only it may change");
		await shop.Do("fixed", "dam-art", "HEAD");

		(await shop.DoIn("otter", "take")).ShouldContain("# Group dam-room: taken by otter on ");
		await shop.DoIn("otter", "mended", "the-flood/the-dam", "It breaks.", "--nothing-to-show");
		await shop.Do("back", "dam-art", "It is upside down");
		(await shop.Fail("fixed", "dam-room", "HEAD")).ShouldContain("hasn't read something in the log");
		(await shop.DoIn("otter", "news")).ShouldContain("| dam-art, which it comes after, was sent back: It is upside down");
		await shop.DoIn("fox", "take", "dam-art");
		await shop.DoIn("fox", "mended", "the-flood/the-dam", "The right way up.", "--nothing-to-show");
		await shop.Do("fixed", "dam-art", "HEAD");
		(await shop.Do("done", "dam-art")).ShouldContain("dam-room still builds some of the-flood/the-dam.");
		await shop.DoIn("otter", "news");
		await shop.Do("fixed", "dam-room", "HEAD");
		var decision = (await shop.Do("unbuilt")).Trim().Split(' ')[0];
		(await shop.Do("done", "dam-room")).ShouldContain($"If all of the-flood/the-dam is in the game now, say so of {decision}: cairnel built {decision} <commit>");
		(await shop.Do("log", "--group", "dam-art")).ShouldContain("dam-art was sent back: It is upside down");
	}

	[Test]
	public async Task What_one_tells_the_others_is_read_by_each_of_them()
	{
		await using var shop = await Planned();
		foreach (var name in (string[])["one", "two"])
		{
			await shop.Do("group", name, "the-flood/the-dam");
			await Ready(shop, name, "Some of it.");
		}
		await shop.DoIn("fox", "take", "one");
		await shop.DoIn("otter", "take", "two");

		await shop.DoIn("fox", "tell", "two", "The doors open by themselves");
		await shop.DoIn("fox", "tell", "--everybody", "Saves are at 4");
		var number = (await shop.DoIn("fox", "tell", "--for-now", "Change", "no", "model")).Trim().Split(' ')[^1];

		(await shop.DoIn("fox", "news")).ShouldContain("Nothing is new for whoever builds one.");
		// Somebody else looking at it doesn't make it read
		(await shop.DoIn("fox", "news", "two")).ShouldContain("Saves are at 4");
		var news = await shop.DoIn("otter", "news");
		news.ShouldContain("a program that calls itself fox on ");
		foreach (var text in (string[])["| The doors open by themselves", "| Saves are at 4", "# What goes for everybody now"])
			news.ShouldContain(text);
		(await shop.DoIn("otter", "news")).ShouldContain("Nothing is new for whoever builds two.");
		(await shop.Fail("news")).ShouldContain("Nothing is being built in this folder");

		await shop.Do("over", number);
		(await shop.DoIn("otter", "news")).ShouldNotContain("Change no model");
		(await shop.Do("log")).ShouldContain("for everybody until it is taken back (over):");
	}

	[Test]
	public async Task Whoever_builds_something_can_have_it_come_after_what_they_asked_for()
	{
		await using var shop = await Planned();
		shop.File("what.md", "What is there to see?");
		await shop.Do("group", "room", "the-flood/the-dam", "--alone", "heron.blend");
		await shop.Do("ready", "room", "--now");
		await shop.Do("take");
		await shop.Do("group", "hat", "the-flood/the-dam", "--alone", "heron.blend");
		(await shop.Fail("group", "room", "--after", "hat")).ShouldContain("room has to be done with heron.blend first, and let go of it.");
		await shop.Do("free", "room", "heron.blend");
		await shop.Do("group", "room", "--after", "hat");
		(await shop.Fail("group", "room", "the-flood/the-dam")).ShouldContain("Begin a new group");

		var question = (await shop.Do("ask", "Is the hat right?", "what.md", "--after", "hat")).Trim().TrimEnd('.').Split(' ')[^1];
		(await shop.Do("questions")).ShouldContain("put off");
		(await shop.Do("question", question)).ShouldContain("Comes after the group hat (which isn't in the game yet)");
		await shop.Do("change", question, "--after", "nothing");
		(await shop.Do("question", question)).ShouldNotContain("Comes after");
		await shop.Do("group", "hat", "--alone", "nothing", "--needs", "blender");
		var hat = await shop.Do("group", "hat");
		hat.ShouldNotContain("Alone:");
		hat.ShouldContain("| Needs: blender");
	}

	[Test]
	public async Task Whether_a_fix_is_right_can_be_asked_before_it_is_in_and_it_can_still_be_sent_back()
	{
		await using var shop = await Workshop.InRepository();
		await shop.Report("trusted", "The pipe ends in the air");
		shop.File("known.md", "It was in the air.");
		(await shop.Fail("group", "piipes", "--after", "nothing")).ShouldContain("There is no group piipes.");
		await shop.Do("group", "pipes", "1001");
		await shop.Do("group", "pipes", "pipes.md");
		shop.File("pipes.md", shop.Read("pipes.md").Replace("## What is wrong\n", "## What is wrong\n\nAll of it\n", StringComparison.Ordinal).Replace("## How to check it\n", "## How to check it\n\nLook\n", StringComparison.Ordinal));
		await shop.Do("ready", "pipes", "pipes.md", "--now");
		await shop.Do("has", "blender,gpu", "sound");
		(await shop.Do("has")).ShouldContain("blender, gpu, sound");
		await shop.Do("take");
		await shop.Do("ask", "Is it right now?", "known.md", "--reports", "1001", "--after", "pipes");
		await shop.Do("mended", "1001", "It goes down.", "--nothing-to-show");
		await shop.Do("fixed", "pipes", "HEAD");

		await shop.Do("back", "pipes", "It leaks");

		(await shop.Do("take", "--no-wait")).ShouldContain("# Group pipes: taken by");
	}

	// A game with a plan, one part of which has its yes
	private static async Task<Workshop> Planned()
	{
		var shop = await Workshop.InRepository();
		shop.File("for.md", "The pond runs over.");
		await shop.Do("plan", "the-flood", "The flood", "for.md");
		await shop.Do("part", "the-flood/the-dam", "The dam");
		await shop.Settle("the-flood/the-dam", "The dam", "The dam breaks.");
		return shop;
	}

	private static async Task Ready(Workshop shop, string name, string what)
	{
		await shop.Do("group", name, $"{name}.md");
		shop.File($"{name}.md", shop.Read($"{name}.md").Replace("## What to do\n", $"## What to do\n\n{what}\n", StringComparison.Ordinal));
		await shop.Do("ready", name, $"{name}.md", "--now");
	}
}
