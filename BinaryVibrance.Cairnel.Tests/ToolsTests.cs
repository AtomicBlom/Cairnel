using System.Diagnostics;
using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Format.Fields;
using BinaryVibrance.Cairnel.Tools;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>The package for deploys.</summary>
public sealed class ToolsTests
{
	// What is in docs/example, said in code
	private static VersionDraft Draft(string name = "0.2", string title = "The Heron") => new(name)
	{
		Commit = "5f0c2e9",
		Previous = "0.1",
		Changes = [new Change("5f0c2e9", "The heron looks where it is going")],
		Things =
		[
			new Thing("letter", "for-the-toad", "A letter for the toad", "wall", 12, 3, Group: "garden"),
			new Thing("letter", "for-the-moon", "A letter for the moon", "pond", 4, 1, Group: "garden"),
			new Thing("foe", "heron", title, "pond", 9, 2, Group: "garden", Revision: 2),
		],
		Maps =
		[
			new DraftMap("garden", "The Garden",
			[
				new Piece("wall", 0, 0, 30, 8, "The Warm Wall", "garden"),
				new Piece("pond", 30, 0, 20, 8, "The Pond", "garden"),
				new Piece("cellar", 0, 0, 30, 6, "Under the Flowerpots", "garden", Level: -1),
			]),
		],
		Events = new Dictionary<string, EventKind>
		{
			["fight"] = new(new Dictionary<string, Field> { ["foe"] = Field.Thing("foe"), ["outcome"] = Field.OneOf("won", "lost", "left"), ["seconds"] = Field.Time, ["carrying"] = Field.Several(Field.Thing("letter")) }),
			["ended"] = new(new Dictionary<string, Field> { ["delivered"] = Field.Number, ["replay"] = Field.Recording }),
		},
		Traits = new Dictionary<string, Field> { ["slowly"] = Field.Yes, ["played-with"] = Field.OneOf("keyboard", "controller", "touch") },
		Reports = [JsonElement.Parse("""{ "id": "foes", "title": "Foes" }""")],
	};

	[Test]
	public async Task A_version_described_in_code_is_taken_and_says_the_same_as_the_example()
	{
		await using var running = await Running.Start();
		using var uploader = Uploader(running);
		var built = Draft().Build();
		built.Problems.ShouldBeEmpty();
		built.Check(Encoding.UTF8.GetBytes(Example.Lines)).ShouldBeEmpty();
		built.Check(Encoding.UTF8.GetBytes(Some.First(Some.Id) + "{\"event\":\"dance\",\"time\":1}\n")).ShouldHaveSingleItem().Line.ShouldBe(2);

		(await uploader.Upload(built)).ShouldBeTrue();
		(await uploader.Upload(Draft().Build())).ShouldBeFalse();

		var (mine, example) = (built.Json.Deserialize<GameVersion>(FormatJson.Options)!, JsonSerializer.Deserialize<GameVersion>(Example.Version, FormatJson.Options)!);
		JsonSerializer.Serialize(mine with { Things = null, Maps = [] }, FormatJson.Options).ShouldBe(JsonSerializer.Serialize(example with { Things = null, Maps = [] }, FormatJson.Options));
		JsonSerializer.Deserialize<Thing[]>(built.Files[mine.Things!], FormatJson.Options).ShouldBe(JsonSerializer.Deserialize<Thing[]>(Example.Files[0], FormatJson.Options));
		JsonSerializer.Deserialize<Map>(built.Files[mine.Maps[0].File], FormatJson.Options)!.Pieces.ShouldBe(JsonSerializer.Deserialize<Map>(Example.Files[1], FormatJson.Options)!.Pieces);
	}

	[Test]
	public async Task What_is_in_the_way_of_an_upload_is_said()
	{
		await using var running = await Running.Start();
		using var uploader = Uploader(running);
		await uploader.Upload(Draft().Build());

		(await Should.ThrowAsync<UploadException>(uploader.Upload(Draft(title: "The Stork").Build()))).Message.ShouldContain("a name of its own");
		(await Should.ThrowAsync<UploadException>(uploader.Upload(Draft("Version 3").Build()))).Problems.ShouldHaveSingleItem().ShouldContain("A version's name");
		var unsound = new VersionDraft("0.4") { Events = new Dictionary<string, EventKind> { ["fight"] = new(new Dictionary<string, Field> { ["foe"] = Field.Thing("foe") }) } }.Build();
		(await Should.ThrowAsync<UploadException>(uploader.Upload(unsound))).Problems.ShouldBe(["The field foe of the event fight is a thing of the kind foe, and there is none."]);
		using var stranger = new VersionUploader(running.Address, "snail", running.Key("send"));
		(await Should.ThrowAsync<UploadException>(stranger.Upload(Draft().Build()))).Message.ShouldContain("doesn't know that key");
	}

	[Test]
	public void Every_change_to_a_checkout_has_a_name_of_its_own_and_nothing_is_staged()
	{
		var folder = Directory.CreateTempSubdirectory("cairnel-");
		try
		{
			Git("init", "-q");
			Write("game.txt", "one");
			Write(".gitignore", "bin/");
			Commit("The first");
			var checkout = new Checkout(folder.FullName);
			var first = checkout.Commit;
			checkout.VersionName.ShouldBe(first[..10]);

			Write("bin/built.txt", "built");
			checkout.VersionName.ShouldBe(first[..10]);
			Write("game.txt", "two");
			var changed = checkout.VersionName;
			Write("new.txt", "new");
			string[] names = [first[..10], changed, checkout.VersionName];
			names.Distinct().Count().ShouldBe(3);
			foreach (var name in names)
				(Names.IsVersion(name), name[..10]).ShouldBe((true, first[..10]));
			Git("diff", "--cached", "--name-only").ShouldBeEmpty();
			checkout.VersionName.ShouldBe(names[2]);

			Commit("The heron\tlooks where it is going");
			checkout.VersionName.ShouldBe(checkout.Commit[..10]);
			checkout.ChangesSince(first).ShouldBe([new Change(checkout.Commit, "The heron\tlooks where it is going")]);
			Should.Throw<InvalidOperationException>(() => checkout.ChangesSince("nowhere"));
		}
		finally
		{
			// Git makes its own files read-only, and those can't be deleted on Windows
			foreach (var file in folder.EnumerateFiles("*", SearchOption.AllDirectories))
				file.IsReadOnly = false;
			folder.Delete(recursive: true);
		}

		void Write(string name, string text)
		{
			var path = Path.Combine(folder.FullName, name);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, text);
		}

		void Commit(string title)
		{
			Git("add", "--all");
			Git("-c", "user.name=Snail", "-c", "user.email=snail@example.com", "-c", "commit.gpgsign=false", "commit", "-qm", title);
		}

		string Git(params string[] arguments)
		{
			using var git = Process.Start(new ProcessStartInfo("git", ["-C", folder.FullName, .. arguments]) { RedirectStandardOutput = true })!;
			var said = git.StandardOutput.ReadToEnd();
			git.WaitForExit();
			git.ExitCode.ShouldBe(0);
			return said;
		}
	}

	private static VersionUploader Uploader(Running running) => new(running.Address, "snail", running.Key("version"));
}
