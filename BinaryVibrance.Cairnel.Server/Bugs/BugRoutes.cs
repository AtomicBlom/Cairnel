using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>
/// What can be asked about bug reports: the game sends them, and whoever sorts and fixes them has the rest. Only somebody who has signed in says what
/// becomes of one that isn't vouched for, as programs that read what strangers write may be talked into things.
/// </summary>
internal static class BugRoutes
{
	public static void MapBugs(this RouteGroupBuilder game)
	{
		var bugs = game.MapGroup("/bugs");
		bugs.MapPost("", static (HttpContext context, Visitor visitor) => Take<Bug>(context, visitor, "bug", (bug, files, folder) =>
		{
			if (!bug.IsSound)
				return Answers.Problems("That isn't a bug report.");
			var (kept, isNew) = visitor.Game.Bugs.Keep(bug, files, visitor.Sender, folder);
			if (isNew)
				visitor.Game.News.TellOfBug(kept.Number);
			return Results.Text($"{kept.Number}", statusCode: isNew ? StatusCodes.Status201Created : StatusCodes.Status200OK);
		})).Needs(May.Send).TakesUploads(BugStore.MostOfOne).FromBrowsers();

		bugs.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Bugs.All())).Needs(May.Read);
		bugs.MapGet("/news", static (HttpContext context, Visitor visitor) => TypedResults.ServerSentEvents(visitor.Game.News.Listen(() => visitor.May.HasFlag(May.Read), context.RequestAborted))).Needs(May.Read);
		bugs.MapGet("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Bugs.Find(number) is { } bug ? Results.Json(bug) : Results.NotFound()).Needs(May.Read);
		bugs.MapGet("/{number:int}/files/{file:int}", static (Visitor visitor, int number, int file) => Show(visitor, number, 0, file)).Needs(May.Read);
		bugs.MapPut("/{number:int}/confirmed", static (Visitor visitor, int number) =>
		{
			if (visitor.Found?.Bugs.Confirm(number, visitor.Person?.Name) is not true)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.NoContent();
		}).Needs(May.Own | May.Confirm);
		bugs.MapPatch("/{number:int}/sorting", static (Visitor visitor, int number, SortingChange change) =>
		{
			if (!change.IsSound)
				return Answers.Problems("There can be 40 tags of 60 letters, and a note of 50,000.");
			if (visitor.Game.Bugs.Sort(number, change) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug);
		}).Needs(May.Work).WithMetadata(new SizeLimit(256 << 10));
		bugs.MapDelete("/{number:int}", static (Visitor visitor, int number) =>
		{
			if (visitor.Game.Bugs.Find(number) is not { } bug)
				return Results.NotFound();
			if (!bug.IsVouchedFor && visitor.Person is null)
				return Results.Conflict(new { problems = (string[])["Nobody has confirmed it yet. Somebody who is signed in has to say what becomes of it."] });
			return visitor.Game.Bugs.Delete(number) ? Results.NoContent() : Results.NotFound();
		}).Needs(May.Work);

		bugs.MapPost("/{number:int}/evidence", static (HttpContext context, Visitor visitor, int number) => Take<Finding>(context, visitor, "finding", (finding, files, folder) =>
		{
			if (!finding.IsSound)
				return Answers.Problems("It has to say what was found.");
			if (visitor.Game.Bugs.Keep(number, visitor.Person?.Name, finding, files, folder) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug, statusCode: StatusCodes.Status201Created);
		})).Needs(May.Work).TakesUploads(BugStore.MostOfOne);
		bugs.MapGet("/{number:int}/evidence/{evidence:int}/files/{file:int}", static (Visitor visitor, int number, int evidence, int file) => evidence > 0 ? Show(visitor, number, evidence, file) : Results.NotFound()).Needs(May.Read);
	}

	private static async Task<IResult> Take<T>(HttpContext context, Visitor visitor, string name, Func<T, IReadOnlyList<BugFile>, string, IResult> keep) where T : class
	{
		var store = visitor.Game.Bugs;
		if (context.Request.ContentLength is not { } length)
			return Results.StatusCode(StatusCodes.Status411LengthRequired);
		if (length > BugStore.MostOfOne)
			return Answers.TooMuch;
		if (!store.HasRoomFor(length))
			return Answers.NoRoom;
		var folder = store.Prepare();
		try
		{
			return await BugReader.Read<T>(context.Request, name, folder, context.RequestAborted) is var (said, files) ? keep(said, files, folder) : Answers.Problems($"It has to have a part called {name}, as the documentation says, and then at most eight files.");
		}
		catch (InvalidDataException)
		{
			return Answers.Problems("That isn't a form.");
		}
		finally
		{
			if (Directory.Exists(folder))
				Directory.Delete(folder, recursive: true);
		}
	}

	private static IResult Show(Visitor visitor, int number, int evidence, int file)
	{
		if (visitor.Game.Bugs.Find(number) is not { } bug || visitor.Game.Bugs.Open(bug, evidence, file) is not var (its, contents))
			return Results.NotFound();
		var type = Picture.TypeOf(contents);
		// A picture is shown, and anything else is only ever saved
		return Results.Stream(contents, type, type == Picture.Nothing ? its.Name : null);
	}
}
