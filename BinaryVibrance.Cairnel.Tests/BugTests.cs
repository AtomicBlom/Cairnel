using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Tests;

public sealed class BugTests
{
	[Test]
	public async Task A_bug_report_is_there_with_its_files_just_as_they_were_sent()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");

		var sent = await game.PostAsync("bugs", Some.Bug(text: "The heron is stuck", files: [("../../screen shot.png", Some.Png), ("state.html", "<script>alert(1)</script>"u8.ToArray())]));

		(sent.StatusCode, await sent.Content.ReadAsStringAsync()).ShouldBe((HttpStatusCode.Created, "1001"));
		using var reader = running.Caller("read");
		var kept = await reader.GetFromJsonAsync<JsonElement>("bugs/1001");
		kept.GetProperty("bug").GetProperty("text").GetString().ShouldBe("The heron is stuck");
		kept.GetProperty("bug").GetProperty("about").GetProperty("Piece").GetString().ShouldBe("pond");
		kept.GetProperty("files").EnumerateArray().Select(static file => file.GetProperty("name").GetString()).ShouldBe(["screenshot.png", "state.html"]);

		var picture = await reader.GetAsync("bugs/1001/files/1");
		(picture.Content.Headers.ContentType?.MediaType, picture.Content.Headers.ContentDisposition).ShouldBe(("image/png", null));
		(await picture.Content.ReadAsByteArrayAsync()).ShouldBe(Some.Png);
		// What could be a page is never shown as one
		var page = await reader.GetAsync("bugs/1001/files/2");
		(page.Content.Headers.ContentType?.MediaType, page.Content.Headers.ContentDisposition?.DispositionType).ShouldBe(("application/octet-stream", "attachment"));
		page.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
		(await reader.GetAsync("bugs/1001/files/3")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
	}

	[Test]
	public async Task A_crash_sends_one_without_a_picture()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		(await game.PostAsync("bugs", Some.Form($$"""{"id":"{{Some.Id}}","version":"0.2","made":"2027-01-01T12:00:00Z","text":"It fell over","isCrash":true}"""))).StatusCode.ShouldBe(HttpStatusCode.Created);

		using var reader = running.Caller("read");
		var bug = (await reader.GetFromJsonAsync<JsonElement>("bugs/1001")).GetProperty("bug");
		// What the game said, and nothing that the server thinks of it
		bug.EnumerateObject().Select(static said => said.Name).ShouldBe(["id", "version", "made", "text", "isCrash"]);
	}

	[Test]
	public async Task The_same_one_sent_twice_is_one()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		var id = Some.Id;

		var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => game.PostAsync("bugs", Some.Bug(id, files: [("a.png", Some.Png)]))));

		answers.Count(static answer => answer.StatusCode == HttpStatusCode.Created).ShouldBe(1);
		(await Task.WhenAll(answers.Select(static answer => answer.Content.ReadAsStringAsync()))).Distinct().ShouldBe(["1001"]);
		Folders(running).ShouldBe(["1001"]);
	}

	[Test]
	public async Task It_takes_nothing_that_no_game_would_send()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("send");
		string[] unsound =
		[
			"", "[]", "{}", $$"""{"id":"../../x","version":"0.2","made":"2027-01-01T12:00:00Z"}""", $$"""{"id":"{{Some.Id}}","version":"0.2","made":"now"}""",
			$$"""{"id":"{{Some.Id}}","version":"0.2","made":"2027-01-01T12:00:00Z","text":"{{new string('a', 20_000)}}"}""", $$"""{"id":"{{Some.Id}}","version":"0.2","made":"2027-01-01T12:00:00Z","number":1}""",
		];
		const string Box = """{"shape":"box","x":1,"y":2,"toX":3,"toY":4}""";
		string[] marks = ["""{"shape":"star","x":1,"y":2,"toX":3,"toY":4}""", """{"shape":"box","x":1e9,"y":2,"toX":3,"toY":4}""", """{"shape":"box","x":1}""", "null", string.Join(',', Enumerable.Repeat(Box, 51))];
		foreach (var said in unsound.Concat(marks.Select(static some => $$"""{"id":"{{Some.Id}}","version":"0.2","made":"2027-01-01T12:00:00Z","marks":[{{some}}]}""")))
			(await game.PostAsync("bugs", Some.Form(said))).StatusCode.ShouldBe(HttpStatusCode.BadRequest, said[..Math.Min(90, said.Length)]);
		(await game.PostAsync("bugs", new StringContent("{}"))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await game.PostAsync("bugs", new MultipartFormDataContent { { new ByteArrayContent(Some.Png), "file", "a.png" } })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		(await game.PostAsync("bugs", Some.Bug(files: [.. Enumerable.Range(0, 9).Select(static i => ($"{i}", Some.Png))]))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
		using var huge = new HttpRequestMessage(HttpMethod.Post, "bugs") { Content = new ByteArrayContent([1]) { Headers = { ContentLength = BugStore.MostOfOne + 1 } } };
		huge.Headers.ExpectContinue = true;
		(await game.SendAsync(huge)).StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);

		Folders(running).ShouldBeEmpty();
	}

	[Test]
	public async Task They_outlast_the_server_and_no_number_is_given_twice()
	{
		await using var running = await Running.Start();
		using var game = running.Caller("trusted");
		foreach (var text in (string[])["One", "Two", "Three"])
			await game.PostAsync("bugs", Some.Bug(text: text));
		using (var work = running.Caller("work"))
			(await work.DeleteAsync("bugs/1003")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

		await running.Close();
		Directory.CreateDirectory(running.InGame("bugs", "half.part"));
		await running.Open();

		(await (await game.PostAsync("bugs", Some.Bug(text: "Four"))).Content.ReadAsStringAsync()).ShouldBe("1004");
		Folders(running).ShouldBe(["1001", "1002", "1004"]);
	}

	[Test]
	public async Task It_takes_no_more_than_there_is_room_for()
	{
		await using var running = await Running.Start();
		using var owner = running.Caller("owner");
		using var game = running.Caller("trusted");
		await owner.PutAsJsonAsync("games/snail", new { title = "snail", room = new { bugs = 1 } });
		(await game.PostAsync("bugs", Some.Bug(files: [("big", new byte[900 << 10])]))).StatusCode.ShouldBe(HttpStatusCode.Created);

		(await game.PostAsync("bugs", Some.Bug(files: [("big", new byte[900 << 10])]))).StatusCode.ShouldBe(HttpStatusCode.InsufficientStorage);

		using var work = running.Caller("work");
		await work.DeleteAsync("bugs/1001");
		(await game.PostAsync("bugs", Some.Bug(files: [("big", new byte[900 << 10])]))).StatusCode.ShouldBe(HttpStatusCode.Created);
	}

	[Test]
	public async Task Whoever_is_listening_hears_of_one_as_it_comes_and_of_no_other_game()
	{
		await using var running = await Running.Start();
		await running.Register("moth");
		using var reader = running.Caller("read");
		await using var line = await reader.GetStreamAsync("bugs/news");
		await using var news = SseParser.Create(line).EnumerateAsync().GetAsyncEnumerator();
		(await news.MoveNextAsync()).ShouldBeTrue();
		news.Current.EventType.ShouldBe("listening");

		using var other = running.Caller("send", "moth");
		await other.PostAsync("bugs", Some.Bug());
		await other.PostAsync("bugs", Some.Bug());
		using var game = running.Caller("send");
		await game.PostAsync("bugs", Some.Bug());

		(await news.MoveNextAsync()).ShouldBeTrue();
		(news.Current.EventType, news.Current.Data).ShouldBe(("bug", "1001"));
		using var work = running.Caller("work");
		await game.PostAsync("bugs", Some.Bug());
		(await news.MoveNextAsync()).ShouldBeTrue();
		news.Current.Data.ShouldBe("1002");

		// A listener doesn't keep the server from closing
		await running.Close().WaitAsync(TimeSpan.FromSeconds(10));
	}

	private static IEnumerable<string> Folders(Running running) => Directory.EnumerateDirectories(running.InGame("bugs")).Select(static path => Path.GetFileName(path)).Order();
}
