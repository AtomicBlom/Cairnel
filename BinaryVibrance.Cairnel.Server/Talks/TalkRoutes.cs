using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// What can be said about bug reports, and what can be suggested. Programs suggest and talk, but only somebody who has signed in and runs the game decides.
/// </summary>
internal static class TalkRoutes
{
	private const string Outdated = "Somebody was faster: it isn't as it was when you saw it. Look at it again.";

	public static void MapTalks(this RouteGroupBuilder bugs)
	{
		bugs.MapPut("/{number:int}/thread/{id}", static (Visitor visitor, int number, string id, Saying what) =>
		{
			if (!Names.IsId(id) || !what.IsSound)
				return Answers.Problems("It has to say something, as the documentation says.");
			if (what.Answers is { Count: > 0 } && !visitor.May.HasFlag(May.Confirm))
				return Results.Json(new { problems = (string[])["Only somebody who has signed in and runs the game decides."] }, statusCode: StatusCodes.Status403Forbidden);
			return Change(visitor, number, bug => bug.Hear(what.From(id, visitor.Person?.Name)), Outdated);
		}).Needs(May.Work).WithMetadata(new SizeLimit(SizeLimit.Usually));
		bugs.MapDelete("/{number:int}/thread/{id}", static (Visitor visitor, int number, string id) =>
			Change(visitor, number, bug => bug.TakeBack(id, visitor.Person?.Name), "Only the last word can be taken back, by whoever said it. Say something more instead.")).Needs(May.Work);

		bugs.MapPost("/{number:int}/suggestions", static (Visitor visitor, int number, Suggesting what) => !what.IsSound ? Unsound
			: Suggest(visitor, number, talk => talk.Suggest(its => what.From(its, visitor.Person?.Name)), "There are too many suggestions already.")).Needs(May.Work);
		bugs.MapPut("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion, Suggesting what) => !what.IsSound ? Unsound
			: Suggest(visitor, number, talk => talk.Change(suggestion, what.Version, _ => what.From(suggestion, visitor.Person?.Name)), Outdated)).Needs(May.Work);
		bugs.MapDelete("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion) =>
			Suggest(visitor, number, talk => talk.Withdraw(suggestion), Outdated)).Needs(May.Work);

		bugs.MapGet("/read", static (Visitor visitor) => Results.Json(visitor.Person is { } person ? visitor.Game.Bookmarks.Of(person.Id) : new Dictionary<int, DateTime>())).Needs(May.Read);
		bugs.MapPut("/{number:int}/read", static (Visitor visitor, int number, Reading what) =>
		{
			if (visitor.Person is not { } person)
				return Answers.Problems("Only somebody who has signed in reads.");
			if (visitor.Game.Bugs.Find(number) is null)
				return Results.NotFound();
			visitor.Game.Bookmarks.Put(person.Id, number, what.Until.UtcDateTime, other => visitor.Game.Bugs.Find(other) is not null);
			return Results.NoContent();
		}).Needs(May.Read);
	}

	private static IResult Unsound => Answers.Problems("It has to say what would be done, and the rest as the documentation says.");

	private static IResult Suggest(Visitor visitor, int number, Func<Talk, Talk?> change, string otherwise) => Change(visitor, number, bug => bug.Closed is null && change(bug.Talk ?? Talk.None) is { } talk ? (bug with { Talk = talk }).DealtWith(visitor.Person?.Name) : null, otherwise);

	private static IResult Change(Visitor visitor, int number, Func<KeptBug, KeptBug?> change, string otherwise)
	{
		if (visitor.Game.Bugs.Find(number) is null)
			return Results.NotFound();
		if (visitor.Game.Bugs.Change(number, change) is not { } bug)
			return BugRoutes.Refuse(otherwise);
		visitor.Game.News.TellOfBug(number);
		return Results.Json(bug);
	}

	/// <param name="Until">When the last word was said that somebody has read.</param>
	internal sealed record Reading(DateTimeOffset Until);
}
