using System.Text.Json;
using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// What can be said about bug reports, and what can be suggested. Programs suggest and talk, but only whoever runs the game decides: somebody who has
/// signed in, or has the key that speaks for them.
/// </summary>
internal static class TalkRoutes
{
	private const string Outdated = "Somebody was faster: it isn't as it was when you saw it. Look at it again.";
	private const long MostOfSuggestion = 1 << 20;

	public static void MapTalks(this RouteGroupBuilder bugs)
	{
		bugs.MapPut("/{number:int}/thread/{id:guid}", static (Visitor visitor, int number, Guid id, Saying what) =>
		{
			if (!what.IsSound)
				return Answers.Problems("It has to say something, as the documentation says.");
			return what.Answers is { Count: > 0 } && !visitor.Decides ? NotTheirs
				: Change(visitor, number, bug => bug.Hear(what.From($"{id:N}", visitor)), Outdated);
		}).Needs(May.Work | May.Vouch);
		bugs.MapDelete("/{number:int}/thread/{id:guid}", static (Visitor visitor, int number, Guid id) =>
			Change(visitor, number, bug =>
			{
				if (bug.TakeBack($"{id:N}", visitor.Person?.Name) is not { } changed)
					return null;
				visitor.Game.Bugs.Keep(number, Seal.Of(bug.Talk!.Messages[^1]), null);
				return changed;
			}, "Only the last word can be taken back, by whoever said it, until somebody has done something about it. Say something more instead.")).Needs(May.Work);

		bugs.MapGet("/{number:int}/suggestions", static (Visitor visitor, int number) =>
			visitor.Game.Bugs.Find(number) is { } bug ? Results.Json((bug.Talk?.Suggestions ?? []).Select(one => See(visitor, bug, one))) : Results.NotFound()).Needs(May.Read);
		bugs.MapGet("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion) =>
			visitor.Game.Bugs.Find(number) is { } bug && bug.Talk?.Find(suggestion) is { } one ? Results.Json(See(visitor, bug, one)) : Results.NotFound()).Needs(May.Read);
		bugs.MapPost("/{number:int}/suggestions", static (Visitor visitor, int number, Suggesting what) => Suggest(visitor, number, null, what, static (talk, make) => talk.Suggest(make), "There are too many suggestions already."))
			.Needs(May.Work).WithMetadata(new SizeLimit(MostOfSuggestion));
		bugs.MapPut("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion, Suggesting what) =>
			Suggest(visitor, number, suggestion, what, (talk, make) => talk.Change(suggestion, what.Version, () => make(suggestion)), Outdated)).Needs(May.Work).WithMetadata(new SizeLimit(MostOfSuggestion));
		bugs.MapDelete("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion) =>
			Change(visitor, number, bug => bug.Talk?.Withdraw(suggestion) is { } talk ? (bug with { Talk = talk }).DealtWith(visitor.Person?.Name) : null, Outdated)).Needs(May.Work);
		bugs.MapPut("/{number:int}/suggestions/{suggestion:int}/answer", Answer).Needs(May.Work | May.Vouch);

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

	private static IResult NotTheirs => Results.Json(new { problems = (string[])["Only whoever runs the game decides: somebody who has signed in, or has its trusted key."] }, statusCode: StatusCodes.Status403Forbidden);

	// A program of theirs, which has shown it to them. It may not have heard that an answer came through, and then sends it again
	private static IResult Answer(Visitor visitor, int number, int suggestion, Answering what)
	{
		if (!visitor.Decides)
			return NotTheirs;
		if (!what.IsSound)
			return Answers.Problems("It has to say yes, no, words or talk, and the rest as the documentation says.");
		var bugs = visitor.Game.Bugs;
		if (bugs.Find(number)?.Talk?.Find(suggestion) is null)
			return Results.NotFound();
		IResult? refused = null;
		var isNew = false;
		var changed = bugs.Change(number, bug =>
		{
			var talk = bug.Talk!;
			var one = talk.Find(suggestion)!;
			refused = bug.Closed is not null || one.IsWithdrawn ? Results.Conflict(new { problems = (string[])["Nobody has to decide about that any more."], isOpen = false })
				: one.Version != what.Version ? Results.Conflict(new { problems = (string[])[Outdated], version = one.Version })
				: !bug.IsVouchedFor && visitor.Person is null ? Results.Conflict(new { problems = (string[])["Somebody else reported it. Somebody who has signed in has to say first that it is to be dealt with."], needsConfirming = true })
				: null;
			if (refused is not null)
				return null;
			if (talk.AnswerTo(one) is var (answer, message) && answer.Says == what.Says && message.Text == (what.Text?.Trim() ?? "") && IsSame(answer.Sealed > 0 ? bugs.Open(number, Seal.Of(message)) : null, what.Contents))
				return bug;
			var said = what.From(suggestion, visitor);
			if (bug.Hear(said) is not { } heard)
				return null;
			isNew = true;
			if (what.Contents is not null)
				bugs.Keep(number, Seal.Of(said), what.Contents);
			return heard;
		});
		if (changed is null)
			return refused ?? BugRoutes.Refuse("There is no room for more.");
		if (isNew)
			visitor.Game.News.TellOfBug(number);
		return Results.Json(See(visitor, changed, changed.Talk!.Find(suggestion)!));
	}

	private static bool IsSame(JsonElement? one, JsonElement? other) => one is { } was && other is { } now ? JsonElement.DeepEquals(was, now) : one is null && other is null;

	/// <param name="suggestion">The number of the one that is to be another, or null for a new one.</param>
	/// <param name="change">Puts it with the others. It is given what makes it, from the number that it gets.</param>
	private static IResult Suggest(Visitor visitor, int number, int? suggestion, Suggesting what, Func<Talk, Func<int, Suggestion>, Talk?> change, string otherwise)
	{
		if (!what.IsSound)
			return Answers.Problems("It has to say what would be done, in 50,000 letters at most, and the rest as the documentation says.");
		var bugs = visitor.Game.Bugs;
		if (bugs.Find(number) is not { } there || (suggestion is { } old && there.Talk?.Find(old) is null))
			return Results.NotFound();
		Suggestion? made = null;
		var isClosed = false;
		var changed = bugs.Change(number, bug =>
		{
			isClosed = bug.Closed is not null;
			if (isClosed || change(bug.Talk ?? Talk.None, its => made = what.From(its, visitor.Person?.Name)) is not { } talk)
				return null;
			if (what.Contents is not null || suggestion is not null)
				bugs.Keep(number, Seal.Of(made!), what.Contents);
			return (bug with { Talk = talk }).DealtWith(visitor.Person?.Name);
		});
		if (changed is null)
			return BugRoutes.Refuse(isClosed ? "It has been closed, so there is nothing to decide about it." : otherwise);
		visitor.Game.News.TellOfBug(number);
		return Results.Json(See(visitor, changed, changed.Talk!.Find(made!.Number)!), statusCode: suggestion is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
	}

	private static SeenTalk.Suggested See(Visitor visitor, KeptBug bug, Suggestion one) => SeenTalk.See(bug, one, name => visitor.Game.Bugs.Open(bug.Number, name));

	private static IResult Change(Visitor visitor, int number, Func<KeptBug, KeptBug?> change, string otherwise)
	{
		if (visitor.Game.Bugs.Find(number) is null)
			return Results.NotFound();
		if (visitor.Game.Bugs.Change(number, change) is not { } bug)
			return BugRoutes.Refuse(otherwise);
		visitor.Game.News.TellOfBug(number);
		// Whoever may say something may not read everything for that
		return visitor.May.HasFlag(May.Read) ? Results.Json(bug) : Results.NoContent();
	}

	/// <param name="Until">When the last word was said that somebody has read.</param>
	internal sealed record Reading(DateTimeOffset Until);
}
