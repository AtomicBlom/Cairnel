using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>What comes of a command and a server that aren't the same version.</summary>
public sealed class ReleaseTests
{
	private static readonly Version Now = typeof(Server.Site).Assembly.GetName().Version!;

	[Test]
	public async Task A_command_that_is_newer_than_the_server_changes_nothing_and_says_which_one_goes_with_it()
	{
		await using var shop = await Workshop.Start();

		foreach (var words in (string[][])[["tell", "--for-now", "Change nothing"], ["has", "blender"], ["log"]])
		{
			var (code, output, error) = await shop.Run(words, version: new Version(Now.Major, Now.Minor + 1, 0));
			(code, output).ShouldBe((1, ""));
			error.ShouldContain($"the server only {Now.ToString(3)}");
			error.ShouldContain($"dotnet tool update BinaryVibrance.Cairnel.Command --version {Now.ToString(3)} --allow-downgrade");
		}

		(await shop.Do("log")).ShouldContain("Nothing so far");
		(await shop.Do("has")).ShouldNotContain("blender");
	}

	[Test]
	public async Task A_command_that_is_older_goes_on_and_says_once_that_there_is_a_newer_one()
	{
		await using var shop = await Workshop.Start();

		// It asks for more than one thing
		var (code, _, error) = await shop.Run(["reports"], version: new Version(Now.Major, Now.Minor - 1, 7));

		code.ShouldBe(0);
		error.Trim().Split('\n').ShouldHaveSingleItem().ShouldContain($"dotnet tool update BinaryVibrance.Cairnel.Command --version {Now.ToString(3)}");
	}

	[Test]
	public async Task One_that_the_server_has_no_use_for_any_more_has_to_be_brought_up_to_date()
	{
		await using var shop = await Workshop.Start();

		var (code, _, error) = await shop.Run(["reports"], version: new Version(0, 6, 9));

		code.ShouldBe(1);
		error.ShouldContain("which is too old for the server");
		error.ShouldNotContain("--allow-downgrade");
	}

	[Test]
	public async Task What_only_puts_something_right_is_nothing_to_speak_of()
	{
		await using var shop = await Workshop.Start();

		foreach (var build in (int[])[Now.Build + 1, 0])
			(await shop.Run(["reports"], version: new Version(Now.Major, Now.Minor, build))).Error.ShouldBe("");
	}

	[Test]
	public async Task A_server_from_before_it_said_so_is_taken_for_older_before_anything_is_changed_there()
	{
		await using var shop = await Workshop.Start();
		var asked = new List<string>();
		await using var old = WebApplication.CreateSlimBuilder().Build();
		old.Urls.Add("http://127.0.0.1:0");
		old.Run(context =>
		{
			asked.Add(context.Request.Method);
			return context.Response.WriteAsync("[]");
		});
		await old.StartAsync();
		shop.File("data/BinaryVibrance/Cairnel/snail/work-server.txt", $"{old.Urls.First()}\ncairnel_x\n");

		var (code, _, error) = await shop.Run(["tell", "--for-now", "Change nothing"]);

		code.ShouldBe(1);
		error.ShouldContain("--version 0.10.0 --allow-downgrade");
		asked.ShouldBe(["GET"]);
	}

	[Test]
	public async Task Only_whoever_has_to_do_with_a_game_is_told_which_version_the_server_is()
	{
		await using var running = await Running.WithGitHub();
		await running.Join("snail", "dora", "look");
		using var dora = await running.SignedIn("dora");
		using var work = running.Caller("work");
		using var nobody = running.Caller(null);
		using var game = running.Caller("send");

		VersionOf(await work.GetAsync("bugs")).ShouldBe(Now.ToString(3));
		// It is told what its key lacks, and this as well
		VersionOf(await running.Caller("read").PostAsync("log", null)).ShouldBe(Now.ToString(3));
		VersionOf(await nobody.GetAsync("bugs")).ShouldBeNull();
		VersionOf(await game.GetAsync("bugs")).ShouldBeNull();
		VersionOf(await game.PostAsync("bugs", Some.Bug())).ShouldBeNull();

		(await dora.GetFromJsonAsync<JsonElement>("me")).GetProperty("version").GetString().ShouldBe(Now.ToString(3));
		using var away = new HttpClient { BaseAddress = running.Address };
		(await away.GetFromJsonAsync<JsonElement>("me")).TryGetProperty("version", out _).ShouldBeFalse();
	}

	private static string? VersionOf(HttpResponseMessage answer) => answer.Headers.TryGetValues("Cairnel-Version", out var values) ? values.Single() : null;
}
