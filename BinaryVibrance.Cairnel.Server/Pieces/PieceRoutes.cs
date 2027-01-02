using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>
/// What can be asked about the work that there is to do, and about the computers that it is done on. What a piece of work is, its group says. Here it is
/// handed out.
/// </summary>
internal static class PieceRoutes
{
	private const int LongestFolder = 100;

	public static void MapPieces(this RouteGroupBuilder game)
	{
		var pieces = game.MapGroup("/pieces");
		pieces.MapGet("", static (Visitor visitor, string? on) =>
		{
			var (board, standing) = (visitor.Game.Pieces, visitor.Game.Pieces.Stand());
			return Results.Json(standing.Open.Select(piece => SeenPiece.Of(piece, standing, board, on)));
		}).Needs(May.Read);
		pieces.MapPost("/taken", static (Visitor visitor, Taking what) =>
		{
			if (!what.IsSound)
				return Answers.Problems("It has to say in which folder and on which computer it is going to be built.");
			var (group, told, waits, problem) = visitor.Game.Pieces.Take(what.Folder.Trim(), what.Computer, visitor.Person?.Name, what.Name);
			// Whoever may take one may not read everything for that
			var canRead = visitor.May.HasFlag(May.Read);
			if (waits is { Count: > 0 })
				return canRead ? Results.Conflict(new { problems = waits.Select(static wait => wait.Text), waits }) : Results.Conflict();
			if (group is null)
				return problem is not null ? Answers.Refuse(problem) : what.Name is null ? Results.NoContent() : Results.NotFound();
			visitor.Game.News.TellOfGroup(group.Name);
			return canRead ? Results.Json(new { group, told }) : Results.Json(new { group = new { group.Name, group.Version } });
		}).Needs(May.Group);
		pieces.MapGet("/{piece}/news", static (Visitor visitor, string piece) =>
		{
			var standing = visitor.Game.Pieces.Stand();
			return standing.Find(piece) is { IsTaken: true } its ? Results.Json(visitor.Game.Pieces.Unread(its, standing)) : Results.NotFound();
		}).Needs(May.Read);
		pieces.MapPut("/{piece}/news", static (Visitor visitor, string piece, Reading what) =>
		{
			if (visitor.Person is not null)
				return Answers.Problems("Only whoever builds it reads what there is for them.");
			var standing = visitor.Game.Pieces.Stand();
			if (standing.Find(piece) is not { IsTaken: true } its)
				return Results.NotFound();
			var read = visitor.Game.Pieces.Unread(its, standing).Select(static one => one.Id).Intersect(what.Read).ToList();
			visitor.Game.Pieces.Read(its, read);
			if (read.Count > 0)
				visitor.Game.News.TellOfLog();
			return Results.NoContent();
		}).Needs(May.Group);

		var computers = game.MapGroup("/computers");
		computers.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Computers.All())).Needs(May.Read);
		computers.MapPut("/{computer}", static (Visitor visitor, string computer, Having what) =>
		{
			if (!ComputerStore.IsName(computer) || !ComputerStore.AreThings(what.Has))
				return Answers.Problems("A computer's name is made of letters, digits, hyphens, dots and underscores, and what it has is a few words, each without a comma.");
			if (visitor.Game.Computers.Put(computer, what.Has) is not { } there)
				return Answers.Refuse("There are too many computers already. Have one be forgotten that nothing is built on any more.");
			visitor.Game.News.TellOfLog();
			return Results.Json(there);
		}).Needs(May.Group);
		computers.MapDelete("/{computer}", static (Visitor visitor, string computer) =>
		{
			if (!visitor.Game.Computers.Delete(computer))
				return Results.NotFound();
			visitor.Game.News.TellOfLog();
			return Results.NoContent();
		}).Needs(May.Group);
	}

	/// <param name="Name">Which one, or null for the one that comes first.</param>
	private sealed record Taking(string Folder, string Computer, string? Name = null)
	{
		public bool IsSound => Saying.IsName(Folder, LongestFolder) && ComputerStore.IsName(Computer);
	}

	/// <param name="Read">What they have read, as it goes by there.</param>
	private sealed record Reading(IReadOnlyList<string> Read);

	private sealed record Having(IReadOnlyList<string> Has);
}
