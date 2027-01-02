using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>What can be asked about the log of a game, and written in it.</summary>
internal static class LogRoutes
{
	private const int Most = 300;
	private const int LongestText = 4000;
	private const int LongestName = 170;

	public static void MapLog(this RouteGroupBuilder game)
	{
		var log = game.MapGroup("/log");
		log.MapGet("", static (Visitor visitor, int? most, string? plan, string? piece, string? on) =>
		{
			var lines = LogLine.All(visitor.Game).Where(line => (plan is null || line.Plans?.Contains(plan) is true) && (piece is null || line.Piece == piece) && (on is null || on.Equals(line.Computer, StringComparison.OrdinalIgnoreCase))).ToList();
			var newest = Math.Clamp(most ?? Most, 1, Most);
			// What still goes for everybody is never too old to be seen
			return Results.Json(lines.Take(newest).Concat(lines.Skip(newest).Where(static line => line is { Is: LogLine.Sort.Now or LogLine.Sort.OnlyFixes, IsOver: false })));
		}).Needs(May.Read);
		log.MapPost("", static (Visitor visitor, Writing what) =>
		{
			if (!what.IsSound)
				return Answers.Problems($"It has to say something, in {LongestText} letters at most, and which piece of work it is about or that it is for everybody.");
			var (pieces, standing) = (visitor.Game.Pieces, visitor.Game.Pieces.Stand());
			if (what.Piece is { } name && standing.Find(name) is not { Group.Closed: null })
				return Answers.Problems($"There is no piece of work called {name} that isn't done with.");
			return Write(visitor, what.Piece is not null ? Entry.Sort.Piece : what.IsForNow ? Entry.Sort.Now : Entry.Sort.News, what.Text.Trim(), what.Piece, what.As);
		}).Needs(May.Group);
		log.MapPut("/only-fixes", static (Visitor visitor, Switch what) =>
		{
			if (what.Text is { Length: > LongestText })
				return Answers.Problems($"It can say why in {LongestText} letters at most.");
			if (visitor.Game.Log.OnlyFixes is not { } there)
				return what.IsOn ? Write(visitor, Entry.Sort.OnlyFixes, what.Text?.Trim() is { Length: > 0 } why ? why : "Only fixes for now. Nothing else goes in until this is over.", null, null) : Results.NoContent();
			if (what.IsOn)
				return Results.NoContent();
			visitor.Game.Log.End(there.Id, new Closing(DateTime.UtcNow, visitor.Person?.Name));
			visitor.Game.News.TellOfLog();
			return Results.NoContent();
		}).Needs(May.Confirm);
		log.MapPut("/{entry:int}/over", static (Visitor visitor, int entry) =>
		{
			if (visitor.Game.Log.Find(entry) is not { } there)
				return Results.NotFound();
			if (visitor.Person is null && there.From != visitor.Name)
				return Answers.Refuse($"Only whoever wrote it takes it back, or somebody who has signed in. That was {there.By ?? there.As ?? "another key"}.");
			if (there.Is is Entry.Sort.OnlyFixes && !visitor.Decides)
				return Answers.Refuse("Only whoever runs the game has more than fixes be given out again.");
			visitor.Game.Log.End(entry, new Closing(DateTime.UtcNow, visitor.Person?.Name));
			visitor.Game.News.TellOfLog();
			return Results.NoContent();
		}).Needs(May.Group);
	}

	private static IResult Write(Visitor visitor, Entry.Sort sort, string text, string? about, string? name)
	{
		var (pieces, standing, by) = (visitor.Game.Pieces, visitor.Game.Pieces.Stand(), visitor.Person?.Name);
		var unread = pieces.UnreadIn(standing);
		// A key that may do this never speaks for whoever runs the game, so only having signed in tells that
		var entry = visitor.Game.Log.Write(id => new Entry(id, sort, DateTime.UtcNow, text, visitor.Name, about, by, by is null ? name : null, visitor.Decides), visitor.Game.Log.All().Where(one => pieces.IsOver(one, standing, unread)).Select(static one => one.Id).ToHashSet(),
			by is null && name is not null ? [.. standing.Open.Where(piece => piece.IsTaken && piece.Builder == name).Select(static piece => piece.Name)] : []);
		if (entry is null)
			return Answers.Refuse("There is too much in the log already that programs wrote and that still goes. Take some of it back first.");
		visitor.Game.News.TellOfLog();
		return Results.Json(new { entry.Id }, statusCode: StatusCodes.Status201Created);
	}

	/// <param name="Piece">The piece of work that it is about, or null if it is for everybody.</param>
	/// <param name="IsForNow">Whether it goes until somebody takes it back.</param>
	/// <param name="As">What a program calls itself that writes it: the folder that it builds in, and on which computer.</param>
	private sealed record Writing(string Text, string? Piece = null, bool IsForNow = false, string? As = null)
	{
		public bool IsSound => !string.IsNullOrWhiteSpace(Text) && Text.Length <= LongestText && !(Piece is not null && IsForNow) && Saying.IsName(As, LongestName);
	}

	/// <param name="Text">Why, or for how long, if there is something to say about that.</param>
	private sealed record Switch(bool IsOn, string? Text = null);
}
