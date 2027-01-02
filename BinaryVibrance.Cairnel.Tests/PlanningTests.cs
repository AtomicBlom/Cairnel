using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>Writing a plan from the command line, and having its parts agreed.</summary>
public sealed class PlanningTests
{
	private const string Right = "\n\n## How to tell that it is right\n\nThe toad is wet.";

	private static readonly byte[] Picture = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

	[Test]
	public async Task A_plan_is_begun_and_each_part_gets_its_yes()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", $"The dam breaks.{Right}");
		shop.File("why.md", "It was asked for.");
		(await shop.Do("plan", "the-flood", "The flood", "for.md", "--as", "Triage")).ShouldContain("the-flood: The flood (no parts yet)");
		await shop.Do("part", "the-flood/the-heron", "The heron flees");
		var said = await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "why.md", "--or", "It only leaks");
		var question = NumberIn(said);
		(await shop.Do("plans")).ShouldContain("1 to be written, 1 to be agreed");
		await shop.Do("plan", "the-flood", "--parts", "the-dam,the-heron");

		await shop.Answer(question, "", new { suggestion = 1, version = 1, says = "yes" });

		var plan = await shop.Do("plan", "the-flood");
		plan.ShouldContain("| The pond runs over.");
		plan.ShouldContain("the-flood/the-dam: The dam (agreed, and to be built)");
		plan.ShouldContain("| The dam breaks.");
		plan.IndexOf("the-dam", StringComparison.Ordinal).ShouldBeLessThan(plan.IndexOf("the-heron", StringComparison.Ordinal));
		(await shop.Do("unbuilt")).ShouldContain("(the-flood/the-dam)");
		// What is planned isn't what is settled
		(await shop.Do("settled")).ShouldBe("");
		await shop.Do("copy");
		shop.Read("docs/settled/README.md").ShouldNotContain("dam");
	}

	[Test]
	public async Task A_part_that_nobody_could_check_is_put_to_nobody()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", "The dam breaks.");
		await shop.Do("plan", "the-flood", "The flood", "for.md");

		(await shop.Fail("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")).ShouldContain("how whoever builds it can tell");
		(await shop.Do("questions")).ShouldBe("");
	}

	[Test]
	public async Task A_better_one_takes_the_place_of_what_is_being_asked_and_anything_agreed_is_begun_from()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", $"The dam breaks.{Right}");
		shop.File("better.md", $"The dam bursts.{Right}");
		await shop.Do("plan", "the-flood", "The flood", "for.md");
		await shop.Settle("the-pond", "The pond", "It is deep.");
		var question = NumberIn(await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "for.md", "--goes-by", "the-pond"));
		await shop.Answer(question, "", new { suggestion = 1, version = 1, says = "talk", text = "Louder" });

		(await shop.Do("part", "the-flood/the-dam", "The dam", "better.md", "for.md")).ShouldContain($"{question}/1");
		(await shop.Do("page", "the-flood/the-dam", "--suggested")).ShouldContain("The dam bursts.");
		(await shop.Do("page", "the-flood/the-dam", "--suggested")).ShouldContain("It rests on the-pond.");
		(await shop.Fail("page", "the-flood/the-dam")).ShouldContain("Nothing has been agreed");
		await shop.Answer(question, "", new { suggestion = 1, version = 2, says = "yes" });

		(await shop.Fail("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")).ShouldContain("cairnel page the-flood/the-dam");
		await shop.Do("page", "the-flood/the-dam", "from.md");
		shop.File("from.md", shop.Read("from.md").Replace("bursts", "holds"));
		var other = NumberIn(await shop.Do("part", "the-flood/the-dam", "The dam", "from.md", "for.md", "--title", "It holds after all"));
		other.ShouldNotBe(question);
		(await shop.Do("plan", "the-flood")).ShouldContain("This was agreed before:");
		await shop.Answer(other, "", new { suggestion = 1, version = 1, says = "yes" });
		(await shop.Do("page", "the-flood/the-dam")).ShouldContain("The dam holds.");
		(await shop.Do("decided", "holds after all")).ShouldContain("It overturned some of");
	}

	[Test]
	public async Task A_better_one_keeps_what_isnt_said_again()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", $"The dam breaks.{Right}");
		shop.File("pond.md", "---\npage: the-pond\ntitle: The pond\nwas: 0\ngoes by:\n---\nIt is deep.");
		await shop.Do("plan", "the-flood", "The flood", "for.md");
		var question = NumberIn(await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "for.md", "pond.md", "--or", "It only leaks"));
		shop.File("dam.md", $"The dam bursts.{Right}");

		(await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")).ShouldContain("It still changes the-pond as well");
		(await shop.Do("question", $"{question}")).ShouldContain("It only leaks");
		await shop.Answer(question, "", new { suggestion = 1, version = 2, says = "yes" });
		(await shop.Do("page", "the-pond")).ShouldContain("It is deep.");
		(await shop.Do("page", "the-flood/the-dam")).ShouldContain("The dam bursts.");
	}

	[Test]
	public async Task A_part_answers_what_somebody_has_asked_about_it()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", $"The dam breaks.{Right}");
		await shop.Do("plan", "the-flood", "The flood", "for.md");
		await shop.Do("part", "the-flood/the-dam", "The dam");
		var question = NumberIn(await shop.Do("ask", "Who built it?", "for.md", "--pages", "the-flood/the-dam"), "question ");

		(await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")).ShouldContain($"It is {question}/1,");

		var other = NumberIn(await shop.Do("ask", "How old is it?", "for.md", "--pages", "the-flood/the-dam"), "question ");
		await shop.Do("withdraw", $"{question}/1");
		(await shop.Fail("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")).ShouldContain($"{question}, {other} are all open");
	}

	[Test]
	[Arguments("../pond.png", false)]
	[Arguments("//example.com/a/pond.png", false)]
	[Arguments("%2F%2Fexample.com/a/pond.png", false)]
	[Arguments("/pond.png", false)]
	[Arguments("\\\\example.com\\a\\pond.png", true)]
	[Arguments("C:/pond.png", true)]
	public async Task Nothing_is_shown_that_isnt_beside_the_text(string picture, bool isOnlyOnWindows)
	{
		await using var shop = await Workshop.Start();
		await File.WriteAllBytesAsync(shop.In("pond.png"), Picture);
		Directory.CreateDirectory(shop.In("notes"));
		shop.File("notes/text.md", $"![The pond]({picture})");
		(await shop.Fail("ask", "Is it deep?", "notes/text.md")).ShouldContain(isOnlyOnWindows && !OperatingSystem.IsWindows() ? "There is no " : "isn't beside the text");
	}

	[Test]
	public async Task A_picture_beside_a_file_goes_along_and_can_be_had_again()
	{
		await using var shop = await Workshop.Start();
		Directory.CreateDirectory(shop.In("drawn"));
		await File.WriteAllBytesAsync(shop.In("drawn/the pond.png"), Picture);
		shop.File("text.md", "![The pond](<drawn/the pond.png>) and ![again](drawn/the%20pond.png)\n\n`![not](this.png)` and ![there](https://example.com/a.png)\n\n```\n![nor](this.png)\n```");

		var question = NumberIn(await shop.Do("ask", "Is it deep?", "text.md"), "question ");

		using var work = shop.Running.Caller("work");
		var text = (await work.GetFromJsonAsync<JsonElement>($"questions/{question}")).GetProperty("text").GetString()!;
		var hash = text.Split("picture:")[1][..64];
		text.ShouldBe($"![The pond](picture:{hash}) and ![again](picture:{hash})\n\n`![not](this.png)` and ![there](https://example.com/a.png)\n\n```\n![nor](this.png)\n```");
		await shop.Do("picture", $"picture:{hash}", "had.png");
		(await File.ReadAllBytesAsync(shop.In("had.png"))).ShouldBe(Picture);

		shop.File("text.md", "![The pond](pond.png)");
		(await shop.Fail("ask", "Is it deep?", "text.md")).ShouldContain("There is no ");
		shop.File("pond.png", "I am no picture");
		(await shop.Fail("ask", "Is it deep?", "text.md")).ShouldContain("pond.png can't be shown");
	}

	[Test]
	public async Task The_copy_says_where_a_picture_was()
	{
		await using var shop = await Workshop.Start();
		await shop.Settle("the-pond", "The pond", $"It is deep. ![The pond](picture:{new string('a', 64)})");
		await shop.Do("copy");
		shop.Read("docs/settled/the-pond.md").ShouldContain("*(A picture, on the server: The pond)*");
	}

	[Test]
	public async Task A_plan_is_closed_once_all_of_it_is_in_the_game()
	{
		await using var shop = await Workshop.Start();
		shop.File("for.md", "The pond runs over.");
		shop.File("dam.md", $"The dam breaks.{Right}");
		await shop.Do("plan", "the-flood", "The flood", "for.md");
		await shop.Answer(NumberIn(await shop.Do("part", "the-flood/the-dam", "The dam", "dam.md", "for.md")), "", new { suggestion = 1, version = 1, says = "yes" });
		(await shop.Fail("plan", "the-flood", "--close", "Done")).ShouldContain("isn't in the game yet");
		await shop.Do("built", (await shop.Do("unbuilt")).Split(' ')[0], "abc");

		await shop.Do("plan", "the-flood", "--close", "Done");
		(await shop.Do("plans")).ShouldContain("(closed)");
		await shop.Do("plan", "the-flood", "--again");
		(await shop.Do("plans")).ShouldContain("1 in the game");
	}

	private static int NumberIn(string said, string after = "It is ") => int.Parse(said.Split(after)[1].Split('/', '.')[0]);
}
