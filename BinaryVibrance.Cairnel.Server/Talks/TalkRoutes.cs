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
	private const long MostOfSuggestion = 1 << 20;

	private static IResult NotTheirs { get; } = Results.Json(new { problems = (string[])["Only whoever runs the game decides: somebody who has signed in, or has its trusted key."] }, statusCode: StatusCodes.Status403Forbidden);

	private static IResult NotOpen { get; } = Results.Conflict(new { problems = (string[])["Nobody has to decide about that any more."], isOpen = false });

	private static IResult NeedsConfirming { get; } = Results.Conflict(new { problems = (string[])["Somebody else reported it. Somebody who has signed in has to say first that it is to be dealt with."], needsConfirming = true });

	private static IResult Outdated { get; } = BugRoutes.Refuse("Somebody was faster: it isn't as it was when you saw it. Look at it again.");

	private static IResult Full { get; } = BugRoutes.Refuse("There is more said about this one already than there is room for.");

	public static void MapTalks(this RouteGroupBuilder bugs)
	{
		bugs.MapPut("/{number:int}/thread/{id:guid}", Say).Needs(May.Suggest | May.Vouch);
		bugs.MapDelete("/{number:int}/thread/{id:guid}", TakeBack).Needs(May.Suggest);

		bugs.MapGet("/{number:int}/suggestions", static (Visitor visitor, int number) =>
			visitor.Game.Bugs.Find(number) is { } bug ? Results.Json((bug.Talk?.Suggestions ?? []).Select(one => See(visitor, bug, one))) : Results.NotFound()).Needs(May.Read);
		bugs.MapGet("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion) =>
			visitor.Game.Bugs.Find(number) is { Talk: { } talk } bug && talk.Find(suggestion) is { } one ? Results.Json(See(visitor, bug, one) with { Thread = [.. talk.Messages.Select(SeenTalk.See)] }) : Results.NotFound()).Needs(May.Read);
		bugs.MapPost("/{number:int}/suggestions", static (Visitor visitor, int number, Suggesting what) => Suggest(visitor, number, null, what)).Needs(May.Suggest).WithMetadata(new SizeLimit(MostOfSuggestion));
		bugs.MapPut("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion, Suggesting what) => Suggest(visitor, number, suggestion, what)).Needs(May.Suggest).WithMetadata(new SizeLimit(MostOfSuggestion));
		bugs.MapDelete("/{number:int}/suggestions/{suggestion:int}", static (Visitor visitor, int number, int suggestion) =>
			Change(visitor, number, 0, bug => new Outcome(bug.Talk?.Withdraw(suggestion) is { } talk ? (bug with { Talk = talk }).DealtWith(visitor.Person?.Name) : null, Outdated)).ToAnswer(visitor)).Needs(May.Suggest);
		bugs.MapPut("/{number:int}/suggestions/{suggestion:int}/answer", Answer).Needs(May.Suggest | May.Vouch);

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

	private static IResult Say(Visitor visitor, int number, Guid id, Saying what)
	{
		if (!what.IsSound)
			return Answers.Problems("It has to say something, as the documentation says.");
		var said = what.From($"{id:N}", visitor);
		if (said.Answers is not null && !visitor.Decides)
			return NotTheirs;
		return Change(visitor, number, said.Length, bug => said.Answers is not null && bug.NeedsSomebody(said.By) ? new Outcome(null, NeedsConfirming) : new Outcome(bug.Hear(said), Outdated)).ToAnswer(visitor);
	}

	private static IResult TakeBack(Visitor visitor, int number, Guid id)
	{
		Message? said = null;
		var outcome = Change(visitor, number, 0, bug =>
		{
			said = bug.Talk?.Messages.LastOrDefault();
			return new Outcome(bug.TakeBack($"{id:N}", visitor.Name, visitor.Game.Bugs.IsFollowed(number)), BugRoutes.Refuse("Only the last word can be taken back, by whoever said it, until somebody has done something about it. Say something more instead."));
		});
		if (outcome.Bug is not null)
			visitor.Game.Bugs.Keep(number, Seal.Of(said!), null);
		return outcome.ToAnswer(visitor);
	}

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
		var said = what.From(suggestion, visitor);
		var outcome = Change(visitor, number, said.Length + said.Answers![0].Sealed, bug =>
		{
			var (talk, one) = (bug.Talk!, bug.Talk!.Find(suggestion)!);
			if (one.Version == what.Version && talk.AnswerTo(one) is var (answer, message) && !(bug.Objections is [.., var objection] && objection.When > message.When)
				&& what.IsSame(answer, message, answer.Sealed > 0 ? bugs.Open(number, Seal.Of(message)) : null))
				return new Outcome(bug, null);
			return !bug.IsToDecide || one.IsWithdrawn ? new Outcome(null, NotOpen)
				: one.Version != what.Version ? new Outcome(null, Results.Conflict(new { problems = (string[])["There is a newer one than they saw."], version = one.Version }))
				: bug.NeedsSomebody(said.By) ? new Outcome(null, NeedsConfirming)
				: new Outcome(bug.Hear(said), Outdated);
		}, () =>
		{
			if (what.Contents is { } contents)
				bugs.Keep(number, Seal.Of(said), contents);
		});
		if (outcome.Bug is not { Talk: { } now } changed)
			return outcome.Refused!;
		// Whoever may answer may not read everything for that
		return Results.Json(visitor.May.HasFlag(May.Read) ? See(visitor, changed, now.Find(suggestion)!) : SeenTalk.See(changed, now.Find(suggestion)!));
	}

	/// <param name="suggestion">The number of the one that is to be another, or null for a new one.</param>
	private static IResult Suggest(Visitor visitor, int number, int? suggestion, Suggesting what)
	{
		if (!what.IsSound)
			return Answers.Problems("It has to say what would be done, in 50,000 letters at most, and the rest as the documentation says.");
		var bugs = visitor.Game.Bugs;
		if (bugs.Find(number) is not { } there || (suggestion is { } old && there.Talk?.Find(old) is null))
			return Results.NotFound();
		var (was, made) = ((Suggestion?)null, (Suggestion?)null);
		var outcome = Change(visitor, number, what.Text.Length + (Seal.LengthOf(what.Contents) ?? 0), bug =>
		{
			if (!bug.IsToDecide)
				return new Outcome(null, BugRoutes.Refuse(bug.SameAs is { } first ? $"It is the same as {first}, so suggest it there." : "It has been closed, so there is nothing to decide about it."));
			var talk = bug.Talk ?? Talk.None;
			if ((suggestion is { } its ? talk.Change(its, what.Version, what.From(its, visitor)) : talk.Suggest(next => what.From(next, visitor))) is not { } changed)
				return new Outcome(null, Outdated);
			(was, made) = (suggestion is { } same ? talk.Find(same) : null, changed.Find(suggestion ?? changed.Suggestions.Count));
			return new Outcome((bug with { Talk = changed }).DealtWith(visitor.Person?.Name), null);
		}, () =>
		{
			if (what.Contents is { } contents)
				bugs.Keep(number, Seal.Of(made!), contents);
		});
		if (outcome.Bug is not { } now)
			return outcome.Refused!;
		if (was is { Sealed: > 0 })
			bugs.Keep(number, Seal.Of(was), null);
		return Results.Json(See(visitor, now, made!), statusCode: suggestion is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
	}

	private static SeenTalk.Suggested See(Visitor visitor, KeptBug bug, Suggestion one) => SeenTalk.See(bug, one, name => visitor.Game.Bugs.Open(bug.Number, name));

	/// <summary>Have what is said about a bug report be another, if there is room for that.</summary>
	/// <param name="adds">How much more there is of it then.</param>
	/// <param name="keep">Keeps what comes along with it, before the rest is written that says so.</param>
	private static Outcome Change(Visitor visitor, int number, long adds, Func<KeptBug, Outcome> change, Action? keep = null)
	{
		var bugs = visitor.Game.Bugs;
		if (bugs.Find(number) is null)
			return new Outcome(null, Results.NotFound());
		if (adds > 0 && !bugs.MakeRoom(adds))
			return new Outcome(null, Answers.NoRoom);
		var (isNew, outcome) = (false, new Outcome(null, Results.NotFound()));
		var changed = bugs.Change(number, bug =>
		{
			outcome = change(bug);
			if (outcome.Bug is null || ReferenceEquals(outcome.Bug, bug))
				return outcome.Bug;
			if (outcome.Bug.Talk is { IsTooMuch: true })
				return (outcome = new Outcome(null, Full)).Bug;
			keep?.Invoke();
			isNew = true;
			return outcome.Bug;
		});
		if (isNew)
			visitor.Game.News.TellOfBug(number);
		return outcome with { Bug = changed };
	}

	/// <param name="Bug">It as it is now, or null if it was left as it is.</param>
	/// <param name="Refused">Why it was.</param>
	private readonly record struct Outcome(KeptBug? Bug, IResult? Refused)
	{
		// Whoever may say something may not read everything for that
		public IResult ToAnswer(Visitor visitor) => Bug is null ? Refused! : visitor.May.HasFlag(May.Read) ? Results.Json(Bug) : Results.NoContent();
	}

	/// <param name="Until">When the last word was said that somebody has read.</param>
	internal sealed record Reading(DateTimeOffset Until);
}
