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
		bugs.MapPost("", static (HttpContext context, Visitor visitor) => Take<Bug>(context, visitor, May.Send, "bug", (bug, files, coming) =>
		{
			if (!bug.IsSound)
				return Answers.Problems("That isn't a bug report.");
			var (kept, isNew) = visitor.Game.Bugs.Keep(bug, files, visitor.Sender, coming);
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

		bugs.MapPost("/{number:int}/evidence", static (HttpContext context, Visitor visitor, int number) => Take<Finding>(context, visitor, May.Work, "finding", (finding, files, coming) =>
		{
			if (!finding.IsSound)
				return Answers.Problems("It has to say what was found.");
			if (visitor.Game.Bugs.Keep(number, visitor.Person?.Name, finding, files, coming) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug, statusCode: StatusCodes.Status201Created);
		})).Needs(May.Work).TakesUploads(BugStore.MostOfOne);
		bugs.MapGet("/{number:int}/evidence/{evidence:int}/files/{file:int}", static (Visitor visitor, int number, int evidence, int file) => evidence > 0 ? Show(visitor, number, evidence, file) : Results.NotFound()).Needs(May.Read);
	}

	/// <param name="needed">What whoever sends it has to be allowed, for all the time that it takes.</param>
	private static async Task<IResult> Take<T>(HttpContext context, Visitor visitor, May needed, string name, Func<T, IReadOnlyList<BugFile>, Coming, IResult> keep) where T : class
	{
		if (context.Request.ContentLength is not { } length)
			return Results.StatusCode(StatusCodes.Status411LengthRequired);
		if (length > BugStore.MostOfOne)
			return Answers.TooMuch;
		using var coming = visitor.Game.Bugs.Prepare(length, visitor.IsStranger);
		if (coming is null)
			return Answers.NoRoom;
		try
		{
			if (await BugReader.Read<T>(context.Request, name, coming.Folder, context.RequestAborted) is not var (said, files))
				return Answers.Problems($"It has to have a part called {name}, as the documentation says, and then at most eight files.");
			return visitor.Still(needed) ? keep(said, files, coming) : Results.Unauthorized();
		}
		catch (InvalidDataException)
		{
			return Answers.Problems("That isn't a form.");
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
