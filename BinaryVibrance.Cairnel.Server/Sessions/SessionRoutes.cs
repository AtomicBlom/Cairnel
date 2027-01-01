using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>What can be asked about sessions: the game sends them, and can have what it sent be deleted, and whoever makes the game reads them.</summary>
internal static class SessionRoutes
{
	public static void MapSessions(this RouteGroupBuilder game)
	{
		var sessions = game.MapGroup("/sessions");
		sessions.MapPost("/{session}", static async (HttpContext context, Visitor visitor, string session, long from) =>
		{
			using var lines = new MemoryStream();
			await context.Request.Body.CopyToAsync(lines, context.RequestAborted);
			var (taken, length) = visitor.Game.Sessions.Add(session, from, lines.ToArray(), visitor.Sender);
			return Results.Text($"{length}", statusCode: StatusOf(taken));
		}).Needs(May.Send).WithMetadata(new SizeLimit(SessionStore.MostAtOnce)).FromBrowsers();
		// Whoever knows what a copy of the game goes by is the one who plays on it. It is random, and nobody else is ever told
		sessions.MapPost("/forget", static async (HttpContext context, Visitor visitor) =>
		{
			using var body = new StreamReader(context.Request.Body);
			visitor.Game.Sessions.Forget((await body.ReadToEndAsync(context.RequestAborted)).Trim());
			return Results.NoContent();
		}).Needs(May.Send).WithMetadata(new SizeLimit(1 << 10)).FromBrowsers();
		sessions.MapPut("/{session}/recordings/{hash}", static async (HttpContext context, Visitor visitor, string session, string hash) =>
		{
			if (context.Request.ContentLength is not { } length)
				return Results.StatusCode(StatusCodes.Status411LengthRequired);
			if (length > RecordingStore.MostOfOne)
				return Answers.TooMuch;
			if (!visitor.Game.Sessions.Recordings.HasRoomFor(length))
				return Answers.NoRoom;
			var taken = await visitor.Game.Sessions.Keep(session, hash, context.Request.Body, context.RequestAborted);
			// So that nothing that only answers for the server is taken for it
			return Results.Text(taken == Taken.Kept ? hash : "", statusCode: StatusOf(taken));
		}).Needs(May.Send).TakesUploads(RecordingStore.MostOfOne).FromBrowsers();

		sessions.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Sessions.All())).Needs(May.Read);
		sessions.MapGet("/counted", static (HttpContext context, Visitor visitor, string? against) =>
			Results.Stream(to => CountedSessions.Write(visitor.Game.Sessions, visitor.Game.Versions, against is null ? null : visitor.Game.Versions.Find(against), to, context.RequestAborted), "application/jsonl")).Needs(May.Read);
		sessions.MapGet("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Sessions.Read(number) is { } lines ? Results.Bytes(lines, "application/jsonl") : Results.NotFound()).Needs(May.Read);
		sessions.MapGet("/{number:int}/aside", static (Visitor visitor, int number) =>
		{
			if (visitor.Game.Sessions.Find(number) is not { } session || visitor.Game.Sessions.Read(number) is not { } lines)
				return Results.NotFound();
			var version = visitor.Game.Versions.Find(session.Version);
			return Results.Json(new { session.Version, IsKnown = version is not null, Aside = version is null ? [] : SessionCheck.Of(version, lines) });
		}).Needs(May.Read);
		sessions.MapGet("/{number:int}/recordings/{hash}", static (Visitor visitor, int number, string hash) =>
			visitor.Game.Sessions.Recordings.Open(number, hash) is { } file ? Results.Stream(file, "application/octet-stream", hash) : Results.NotFound()).Needs(May.Read);
		sessions.MapDelete("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Sessions.Delete(number) ? Results.NoContent() : Results.NotFound()).Needs(May.Work);
	}

	private static int StatusOf(Taken taken) => taken switch
	{
		Taken.Kept => StatusCodes.Status200OK,
		Taken.OutOfPlace => StatusCodes.Status409Conflict,
		Taken.TooLong => StatusCodes.Status413PayloadTooLarge,
		Taken.Full => StatusCodes.Status507InsufficientStorage,
		_ => StatusCodes.Status400BadRequest,
	};
}
