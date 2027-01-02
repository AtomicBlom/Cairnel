using System.Text.Json;
using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// What can be said about the things of one sort, and what can be suggested. Programs suggest and talk, but only whoever runs the game decides: somebody
/// who has signed in, or has the key that speaks for them.
/// </summary>
/// <typeparam name="TId">What each of those goes by.</typeparam>
/// <typeparam name="T">What they are.</typeparam>
/// <param name="topics">Where they are.</param>
/// <param name="bookmarks">How far they have been read.</param>
/// <param name="tell">Tells whoever listens that there is something new about one.</param>
internal sealed class TalkRoutes<TId, T>(Func<Game, ITopics<TId, T>> topics, Func<Game, Bookmarks<TId>> bookmarks, Action<News, TId> tell) where TId : notnull where T : class, ITopic<T>
{
	private const long MostOfSuggestion = 1 << 20;

	private static readonly IResult NotTheirs = Results.Json(new { problems = (string[])["Only whoever runs the game decides: somebody who has signed in, or has its trusted key."] }, statusCode: StatusCodes.Status403Forbidden);

	private static readonly IResult NotOpen = Results.Conflict(new { problems = (string[])["Nobody has to decide about that any more."], isOpen = false });

	private static readonly IResult NeedsConfirming = Results.Conflict(new { problems = (string[])["Somebody else reported it. Somebody who has signed in has to say first that it is to be dealt with."], needsConfirming = true });

	private static readonly IResult Outdated = Answers.Refuse("Somebody was faster: it isn't as it was when you saw it. Look at it again.");

	private static readonly IResult Full = Answers.Refuse("There is more said about this one already than there is room for.");

	/// <param name="all">Where all of them are.</param>
	/// <param name="topic">Where one of them is in there, with what it goes by as <c>topic</c>.</param>
	public void Map(RouteGroupBuilder all, string topic)
	{
		all.MapGet("/read", (Visitor visitor) => Results.Json(visitor.Person is { } person ? bookmarks(visitor.Game).Of(person.Id) : new Dictionary<TId, DateTime>())).Needs(May.Read);
		var one = all.MapGroup(topic);
		one.MapPut("/read", Read).Needs(May.Read);
		one.MapPut("/thread/{id:guid}", Say).Needs(May.Suggest | May.Vouch);
		one.MapDelete("/thread/{id:guid}", TakeBack).Needs(May.Suggest);

		one.MapGet("/suggestions", (Visitor visitor, TId topic) =>
			topics(visitor.Game).Find(topic) is { } its ? Results.Json((its.Talk?.Suggestions ?? []).Select(suggestion => See(visitor, topic, its, suggestion))) : Results.NotFound()).Needs(May.Read);
		one.MapGet("/suggestions/{suggestion:int}", (Visitor visitor, TId topic, int suggestion) =>
			topics(visitor.Game).Find(topic) is { Talk: { } talk } its && talk.Find(suggestion) is { } there ? Results.Json(See(visitor, topic, its, there) with { Thread = [.. talk.Messages.Select(SeenTalk.See)] }) : Results.NotFound()).Needs(May.Read);
		one.MapPost("/suggestions", (Visitor visitor, TId topic, Suggesting what) => Suggest(visitor, topic, null, what)).Needs(May.Suggest).WithMetadata(new SizeLimit(MostOfSuggestion));
		one.MapPut("/suggestions/{suggestion:int}", (Visitor visitor, TId topic, int suggestion, Suggesting what) => Suggest(visitor, topic, suggestion, what)).Needs(May.Suggest).WithMetadata(new SizeLimit(MostOfSuggestion));
		one.MapDelete("/suggestions/{suggestion:int}", (Visitor visitor, TId topic, int suggestion) =>
			Change(visitor, topic, 0, its => topics(visitor.Game).Kept(its, suggestion) is { } why ? new Outcome(null, Answers.Refuse(why))
				: new Outcome(its.Talk?.Withdraw(suggestion) is { } talk ? its.TakenBack(talk).DealtWith(visitor.Person?.Name) : null, Outdated)).ToAnswer(visitor)).Needs(May.Suggest);
		one.MapPut("/suggestions/{suggestion:int}/answer", Answer).Needs(May.Suggest | May.Vouch);
	}

	private IResult Read(Visitor visitor, TId topic, Reading what)
	{
		if (visitor.Person is not { } person)
			return Answers.Problems("Only somebody who has signed in reads.");
		var there = topics(visitor.Game);
		if (there.Find(topic) is null)
			return Results.NotFound();
		bookmarks(visitor.Game).Put(person.Id, topic, what.Until.UtcDateTime, other => there.Find(other) is not null);
		return Results.NoContent();
	}

	private IResult Say(Visitor visitor, TId topic, Guid id, Saying what)
	{
		if (!what.IsSound)
			return Answers.Problems("It has to say something, as the documentation says.");
		var said = what.From($"{id:N}", visitor);
		if (said.Answers is not null && !visitor.Decides)
			return NotTheirs;
		var there = topics(visitor.Game);
		return Change(visitor, topic, said.Length, its => said.Answers is not null && there.NeedsSomebody(its, said.By) ? new Outcome(null, NeedsConfirming)
			: (its.Talk?.Hindrance(said) ?? there.Objection(its, said)) is { } objection ? new Outcome(null, Answers.Refuse(objection))
			: new Outcome(its.Hear(said), its.Settled is { } why ? Answers.Refuse(why) : Outdated)).ToAnswer(visitor);
	}

	private IResult TakeBack(Visitor visitor, TId topic, Guid id)
	{
		var there = topics(visitor.Game);
		Message? said = null;
		var outcome = Change(visitor, topic, 0, its =>
		{
			said = its.Talk?.Messages.LastOrDefault();
			return new Outcome(there.TakeBack(its, $"{id:N}", visitor.Name), Answers.Refuse("Only the last word can be taken back, by whoever said it, until somebody has done something about it. Say something more instead."));
		});
		if (outcome.Its is not null)
			there.Keep(topic, Seal.Of(said!), null);
		return outcome.ToAnswer(visitor);
	}

	// A program of theirs, which has shown it to them. It may not have heard that an answer came through, and then sends it again
	private IResult Answer(Visitor visitor, TId topic, int suggestion, Answering what)
	{
		if (!visitor.Decides)
			return NotTheirs;
		if (!what.IsSound)
			return Answers.Problems("It has to say yes, no, words or talk, and the rest as the documentation says.");
		var there = topics(visitor.Game);
		if (there.Find(topic)?.Talk?.Find(suggestion) is not { } asked)
			return Results.NotFound();
		var said = what.From(asked, visitor);
		var outcome = Change(visitor, topic, said.Length + said.Answers![0].Sealed, its =>
		{
			var (talk, one) = (its.Talk!, its.Talk!.Find(suggestion)!);
			if (one.Version == what.Version && talk.AnswerTo(one) is var (answer, message) && !(its.Doubted > message.When)
				&& what.IsSame(answer, message, answer.Sealed > 0 ? there.Open(topic, Seal.Of(message)) : null))
				return new Outcome(its, null);
			return its.Settled is not null || one.IsWithdrawn ? new Outcome(null, NotOpen)
				: one.Version != what.Version ? new Outcome(null, Results.Conflict(new { problems = (string[])["There is a newer one than they saw."], version = one.Version }))
				: there.NeedsSomebody(its, said.By) ? new Outcome(null, NeedsConfirming)
				: (talk.Hindrance(said) ?? there.Objection(its, said)) is { } objection ? new Outcome(null, Answers.Refuse(objection))
				: new Outcome(its.Hear(said), Outdated);
		}, () =>
		{
			if (what.Contents is { } contents)
				there.Keep(topic, Seal.Of(said), contents);
		});
		if (outcome.Its is not { Talk: { } now } changed)
			return outcome.Refused!;
		// Whoever may answer may not read everything for that
		return Results.Json(visitor.May.HasFlag(May.Read) ? See(visitor, topic, changed, now.Find(suggestion)!) : SeenTalk.See(changed, now.Find(suggestion)!));
	}

	/// <param name="suggestion">The number of the one that is to be another, or null for a new one.</param>
	private IResult Suggest(Visitor visitor, TId topic, int? suggestion, Suggesting what)
	{
		if (!what.IsSound)
			return Answers.Problems("It has to say what would be done, in 50,000 letters at most, and the rest as the documentation says.");
		var all = topics(visitor.Game);
		if (all.Find(topic) is not { } there || (suggestion is { } old && there.Talk?.Find(old) is null))
			return Results.NotFound();
		var (was, made) = ((Suggestion?)null, (Suggestion?)null);
		var outcome = Change(visitor, topic, what.Length + (Seal.LengthOf(what.Contents) ?? 0), its =>
		{
			if (its.Settled is { } why)
				return new Outcome(null, Answers.Refuse(why));
			if (suggestion is { } changing && all.Kept(its, changing) is { } kept)
				return new Outcome(null, Answers.Refuse(kept));
			var talk = its.Talk ?? Talk.None;
			var (shaped, problem) = all.Shape(what.From(suggestion ?? 0, visitor), what);
			if (shaped is null)
				return new Outcome(null, Answers.Refuse(problem!));
			if (what.Quote is { } quote && !all.Says(its, quote))
				return new Outcome(null, Answers.Refuse("Nobody wrote that there. Only the words of a bug report can be quoted, and only as they are."));
			if (shaped.After?.All(other => other < (suggestion ?? talk.Suggestions.Count + 1) && talk.Find(other) is { IsWithdrawn: false }) is false)
				return new Outcome(null, Answers.Refuse("It can only come after something that was suggested before it and that nobody has taken back."));
			var version = all.NextVersion(suggestion is null ? 0 : what.Version);
			if ((suggestion is { } number ? talk.Change(number, what.Version, version, shaped) : talk.Suggest(version, next => shaped with { Number = next })) is not { } changed)
				return new Outcome(null, Outdated);
			(was, made) = (suggestion is { } same ? talk.Find(same) : null, changed.Find(suggestion ?? changed.Suggestions.Count));
			return new Outcome(its.With(changed).DealtWith(visitor.Person?.Name), null);
		}, () =>
		{
			if (what.Contents is { } contents)
				all.Keep(topic, Seal.Of(made!), contents);
		});
		if (outcome.Its is not { } now)
			return outcome.Refused!;
		if (was is { Sealed: > 0 })
			all.Keep(topic, Seal.Of(was), null);
		return Results.Json(See(visitor, topic, now, made!), statusCode: suggestion is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
	}

	private SeenTalk.Suggested See(Visitor visitor, TId topic, T its, Suggestion one) => SeenTalk.See(its, one, name => topics(visitor.Game).Open(topic, name));

	/// <summary>Have what is said about one be another, if there is room for that.</summary>
	/// <param name="adds">How much more there is of it then.</param>
	/// <param name="keep">Keeps what comes along with it, before the rest is written that says so.</param>
	private Outcome Change(Visitor visitor, TId topic, long adds, Func<T, Outcome> change, Action? keep = null)
	{
		var there = topics(visitor.Game);
		if (there.Find(topic) is null)
			return new Outcome(null, Results.NotFound());
		if (adds > 0 && !there.MakeRoom(adds, visitor.Decides))
			return new Outcome(null, Answers.NoRoom);
		var (isNew, outcome) = (false, new Outcome(null, Results.NotFound()));
		var changed = there.Change(topic, its =>
		{
			outcome = change(its);
			if (outcome.Its is null || ReferenceEquals(outcome.Its, its))
				return outcome.Its;
			if (outcome.Its.Talk is { IsTooMuch: true })
				return (outcome = new Outcome(null, Full)).Its;
			keep?.Invoke();
			isNew = true;
			return outcome.Its;
		});
		if (isNew)
			tell(visitor.Game.News, topic);
		return outcome with { Its = changed };
	}

	/// <param name="Its">It as it is now, or null if it was left as it is.</param>
	/// <param name="Refused">Why it was.</param>
	private readonly record struct Outcome(T? Its, IResult? Refused)
	{
		// Whoever may say something may not read everything for that
		public IResult ToAnswer(Visitor visitor) => Its is null ? Refused! : visitor.May.HasFlag(May.Read) ? Results.Json(Its) : Results.NoContent();
	}
}
