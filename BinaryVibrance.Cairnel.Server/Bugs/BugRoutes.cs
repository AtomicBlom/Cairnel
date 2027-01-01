using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What can be asked about bug reports: the game sends them, and whoever sorts and fixes them has the rest.</summary>
internal static class BugRoutes
{
	public static void MapBugs(this RouteGroupBuilder game)
	{
		var bugs = game.MapGroup("/bugs");
		bugs.MapPost("", static async (HttpContext context, Visitor visitor) =>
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
				if (await BugReader.Read(context.Request, folder, context.RequestAborted) is not var (bug, files))
					return Answers.Problems("That isn't a bug report.");
				var (kept, isNew) = store.Keep(bug, files, folder);
				if (isNew)
					visitor.Game.News.Tell(kept.Number);
				return Results.Text($"{kept.Number}", statusCode: isNew ? StatusCodes.Status201Created : StatusCodes.Status200OK);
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
		}).Needs(May.Send).TakesUploads(BugStore.MostOfOne).FromBrowsers();

		bugs.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Bugs.All())).Needs(May.Read);
		bugs.MapGet("/news", static (HttpContext context, Visitor visitor) => TypedResults.ServerSentEvents(visitor.Game.News.Listen(context.RequestAborted))).Needs(May.Read);
		bugs.MapGet("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Bugs.Find(number) is { } bug ? Results.Json(bug) : Results.NotFound()).Needs(May.Read);
		bugs.MapGet("/{number:int}/files/{file:int}", static (Visitor visitor, int number, int file) =>
		{
			if (visitor.Game.Bugs.Find(number) is not { } bug || visitor.Game.Bugs.Open(bug, file) is not { } open)
				return Results.NotFound();
			var type = Picture.TypeOf(open);
			// A picture is shown, and anything else is only ever saved
			return Results.Stream(open, type, type == Picture.Nothing ? bug.Files[file - 1].Name : null);
		}).Needs(May.Read);
		bugs.MapDelete("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Bugs.Delete(number) ? Results.NoContent() : Results.NotFound()).Needs(May.Work);
	}
}
