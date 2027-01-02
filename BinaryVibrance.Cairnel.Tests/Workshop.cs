using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>The folder of a game, with a key for its server.</summary>
internal sealed class Workshop : IAsyncDisposable
{
	private readonly string _folder = Directory.CreateTempSubdirectory("cairnel-command-").FullName;

	public required Running Running { get; init; }

	public string KeyFile => In("data/BinaryVibrance/Cairnel/snail/work-server.txt");

	public static async Task<Workshop> Start()
	{
		var workshop = new Workshop { Running = await Running.Start() };
		workshop.File("cairnel.json", """{ "game": "snail" }""");
		workshop.File("data/BinaryVibrance/Cairnel/snail/work-server.txt", $"{workshop.Running.Address}\n{await workshop.Running.KeyWith("read", "report", "sort", "suggest", "group")}\n");
		return workshop;
	}

	/// <summary>The same with a commit in it.</summary>
	public static async Task<Workshop> InRepository()
	{
		var there = await Start();
		foreach (var words in (string[][])[["init", "-q"], ["-c", "user.name=a", "-c", "user.email=a@example.com", "-c", "commit.gpgsign=false", "commit", "-q", "--allow-empty", "-m", "Begin"]])
		{
			using var git = Process.Start(new ProcessStartInfo("git", words) { WorkingDirectory = there.In(".") })!;
			await git.WaitForExitAsync();
			git.ExitCode.ShouldBe(0);
		}
		return there;
	}

	public string In(string name) => Path.GetFullPath(name, _folder);

	public string Read(string name) => System.IO.File.ReadAllText(In(name));

	public string File(string name, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(In(name))!);
		System.IO.File.WriteAllText(In(name), text);
		return name;
	}

	public async Task<string> Do(params string[] words) => await DoIn(".", words);

	/// <summary>The same in a folder in there, as another session would.</summary>
	public async Task<string> DoIn(string folder, params string[] words)
	{
		var (code, output, error) = await Run(words, folder);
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
	public async Task Answer(int question, string text, params object[] answers) => await AnswerTo($"questions/{question}", text, answers);

	/// <summary>The same about anything that is talked about, by where the server has it.</summary>
	public async Task AnswerTo(string path, string text, params object[] answers)
	{
		using var ours = Running.Caller("trusted");
		using var said = await ours.PutAsJsonAsync($"{path}/thread/{Some.Id}", new { text, answers });
		said.IsSuccessStatusCode.ShouldBeTrue(await said.Content.ReadAsStringAsync());
	}

	/// <summary>Have a game send a bug report.</summary>
	/// <param name="kind">Whose game it is: trusted or send.</param>
	public async Task<int> Report(string kind, string text, params (string Name, byte[] What)[] files)
	{
		using var game = Running.Caller(kind);
		using var sent = await game.PostAsync("bugs", Some.Bug(text: text, files: files));
		sent.IsSuccessStatusCode.ShouldBeTrue(await sent.Content.ReadAsStringAsync());
		return int.Parse(await sent.Content.ReadAsStringAsync());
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
		// Git makes its own files read-only, and those can't be deleted on Windows
		foreach (var file in new DirectoryInfo(_folder).EnumerateFiles("*", SearchOption.AllDirectories))
			file.IsReadOnly = false;
		Directory.Delete(_folder, recursive: true);
	}

	/// <param name="version">Which version the command takes itself for, if it isn't the one that it is.</param>
	public async Task<(int Code, string Output, string Error)> Run(string[] words, string folder = ".", Version? version = null)
	{
		Directory.CreateDirectory(In(folder));
		var (output, error) = (new StringWriter(), new StringWriter());
		return (await new Command.Cairnel(output, error, In("home"), In("data"), In(folder), version).Do(words), $"{output}", $"{error}");
	}
}
