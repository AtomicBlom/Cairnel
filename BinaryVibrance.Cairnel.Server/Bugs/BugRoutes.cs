using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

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
		new TalkRoutes<int, KeptBug>(static game => game.Bugs, static game => game.ReadBugs, static (news, number) => news.TellOfBug(number)).Map(bugs, "/{topic:int}");
		bugs.MapPost("", static (HttpContext context, Visitor visitor) => Take<Bug>(context, visitor, May.Send | May.Report, "bug", BugStore.MostOfOne, (bug, files, coming) =>
		{
			if (!bug.IsSound)
				return Answers.Problems("That isn't a bug report.");
			var sender = visitor.Sender;
			if (bug is not { As: null, Kind: null } && !sender.IsProgram)
				return Answers.Problems("Only a program that reports what it found says what it is called and what kind of report it is, with a key for that.");
			if (visitor.Game.Bugs.Keep(bug, files, sender, coming) is not var (kept, isNew))
				return Answers.Refuse($"There are {BugStore.MostOfPrograms} already that programs found and that wait for whoever runs the game.");
			if (isNew)
				visitor.Game.News.TellOfBug(kept.Number);
			return Results.Text($"{kept.Number}", statusCode: isNew ? StatusCodes.Status201Created : StatusCodes.Status200OK);
		})).Needs(May.Send | May.Report).TakesUploads(BugStore.MostOfOne).FromBrowsers();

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
			if (visitor.Game.Bugs.Sort(number, change, visitor.Person?.Name) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug);
		}).Needs(May.Sort).WithMetadata(new SizeLimit(256 << 10));
		bugs.MapPut("/{number:int}/same-as/{other:int}", static (Visitor visitor, int number, int other) =>
		{
			if (visitor.Game.Bugs.Find(number) is not { } bug)
				return Results.NotFound();
			if (other == number || visitor.Game.Bugs.FirstOf(other) is not { } first || first.Number == number)
				return Answers.Problems("It can only be the same as another report that is there, and that isn't the same as this one already.");
			if (bug.IsVouchedFor && !first.IsVouchedFor)
				return Answers.Refuse("Somebody vouches for this one, and nobody for the other. Say of the other that it is the same as this.");
			if (visitor.Person is null && first is { IsVouchedFor: false, IsFound: true } && (bug is { IsVouchedFor: false, IsFound: false } || visitor.Game.Bugs.IsFollowedByStrangers(number)))
				return Answers.Refuse("A player sent this one, and a program found the other. Say of the other that it is the same as this.");
			var changed = visitor.Game.Bugs.Join(number, other, visitor.Person?.Name);
			foreach (var one in changed)
				visitor.Game.News.TellOfBug(one.Number);
			return changed is [var its, ..] ? Results.Json(its) : Results.NotFound();
		}).Needs(May.Sort);
		bugs.MapDelete("/{number:int}/same-as", static (Visitor visitor, int number) =>
		{
			if (visitor.Game.Bugs.Part(number) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug);
		}).Needs(May.Sort);
		bugs.MapPut("/{number:int}/closed", static (Visitor visitor, int number, Remark why) => End(visitor, number, isForGood: false, () =>
		{
			if (!why.IsSound)
				return Answers.Problems("It has to say what became of it.");
			if (!visitor.Game.Bugs.Close(number, visitor.Person?.Name, why.Text))
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.NoContent();
		})).Needs(May.Sort).WithMetadata(new SizeLimit(256 << 10));
		bugs.MapPost("/{number:int}/objections", static (Visitor visitor, int number, Remark what) =>
		{
			if (!what.IsSound)
				return Answers.Problems("It has to say what is still wrong.");
			if (visitor.Found?.Bugs.Object(number, visitor.Person?.Name, what.Text) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug, statusCode: StatusCodes.Status201Created);
		}).Needs(May.Own | May.Confirm).WithMetadata(new SizeLimit(256 << 10));
		bugs.MapDelete("/{number:int}", static (Visitor visitor, int number) => End(visitor, number, isForGood: true, () => visitor.Game.Bugs.Delete(number) ? Results.NoContent() : Results.NotFound())).Needs(May.Delete);

		bugs.MapPost("/{number:int}/evidence", static (HttpContext context, Visitor visitor, int number) => Take<Finding>(context, visitor, May.Sort, "finding", BugStore.MostOfFinding, (finding, files, coming) =>
		{
			if (!finding.IsSound)
				return Answers.Problems("It has to say what was found.");
			if (visitor.Game.Bugs.Keep(number, visitor.Person?.Name, finding, files, coming) is not { } bug)
				return Results.NotFound();
			visitor.Game.News.TellOfBug(number);
			return Results.Json(bug, statusCode: StatusCodes.Status201Created);
		})).Needs(May.Sort).TakesUploads(BugStore.MostOfOne);
		bugs.MapGet("/{number:int}/evidence/{evidence:int}/files/{file:int}", static (Visitor visitor, int number, int evidence, int file) => evidence > 0 ? Show(visitor, number, evidence, file) : Results.NotFound()).Needs(May.Read);
	}

	// What nobody has confirmed is for a person to say, and not for a program. A program may close what a program found, as it may have been wrong, and
	// that can still be seen for a while
	private static IResult End(Visitor visitor, int number, bool isForGood, Func<IResult> end) => visitor.Game.Bugs.Find(number) is not { } bug ? Results.NotFound()
		: !bug.IsVouchedFor && visitor.Person is null && (isForGood || !bug.IsFound || visitor.Game.Bugs.IsFollowedByStrangers(number)) ? Answers.Refuse("Nobody has confirmed it yet. Somebody who is signed in has to say what becomes of it.")
		: end();

	/// <param name="needed">What whoever sends it has to be allowed, for all the time that it takes.</param>
	/// <param name="mostOfFile">The most that one of its files may come to.</param>
	private static async Task<IResult> Take<T>(HttpContext context, Visitor visitor, May needed, string name, long mostOfFile, Func<T, IReadOnlyList<BugFile>, Coming, IResult> keep) where T : class
	{
		if (context.Request.ContentLength is not { } length)
			return Results.StatusCode(StatusCodes.Status411LengthRequired);
		if (length > BugStore.MostOfOne)
			return Answers.TooMuch;
		using var coming = visitor.Game.Bugs.Prepare(length, visitor.IsStranger, isFound: (visitor.May & needed).HasFlag(May.Report));
		if (coming is null)
			return Answers.NoRoom;
		try
		{
			if (await BugReader.Read<T>(context.Request, name, coming.Folder, mostOfFile, context.RequestAborted) is not var (said, files))
				return Answers.Problems($"It has to have a part called {name}, as the documentation says, and then at most eight files, of {mostOfFile >> 20} MB each at most.");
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
		var type = Media.TypeOf(contents);
		// What a browser can show or play is, and anything else is only ever saved. Players ask for a film a piece at a time
		return Results.Stream(contents, type, type == Media.Nothing ? its.Name : null, enableRangeProcessing: true);
	}
}
