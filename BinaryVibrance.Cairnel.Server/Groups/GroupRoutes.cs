using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>What can be asked about groups of bug reports.</summary>
internal static partial class GroupRoutes
{
	private static readonly IResult Unheard = Results.Conflict(new { problems = (string[])["Somebody has said something about it that nobody has done anything about yet. Read that first."], isHeard = false });

	public static void MapGroups(this RouteGroupBuilder game)
	{
		var groups = game.MapGroup("/groups");
		new TalkRoutes<string, SharedGroup>(static game => game.Groups, static game => game.ReadGroups, static (news, name) => news.TellOfGroup(name)).Map(groups, "/{topic}");
		groups.MapGet("", static (Visitor visitor, bool all = false) => Results.Json(visitor.Game.Groups.All(all))).Needs(May.Read);
		groups.MapGet("/{name}", static (Visitor visitor, string name) => visitor.Game.Groups.Find(name) is { } group ? Results.Json(group) : Results.NotFound()).Needs(May.Read);
		groups.MapPut("/{name}", static async (HttpContext context, Visitor visitor, string name, int was, Guid? heard) =>
		{
			if (!Name().IsMatch(name))
				return Answers.Problems("A group's name is made of a to z, 0 to 9 and hyphens, and is at most 80 long. It can't be \"read\".");
			using var body = new StreamReader(context.Request.Body);
			var text = await body.ReadToEndAsync(context.RequestAborted);
			if (!visitor.Still(May.Group))
				return Results.Unauthorized();
			// Whoever fixes what is in it goes by that, and not by whose word it is
			if (visitor.Person is null && visitor.Game.Bugs.Unconfirmed(new SharedGroup(name, 0, text).Numbers) is { } number)
				return Answers.Problems($"Somebody else reported {number}. Somebody who has signed in has to say first that it is to be dealt with.");
			var (writing, problem, isWaiting) = visitor.Game.Pieces.Put(name, was, text, visitor.Person?.Name, heard);
			// Somebody who was going to take it takes another then, as if somebody else had been faster
			return problem is null ? Changed(visitor, name, writing) : !isWaiting ? Answers.Problems(problem) : visitor.May.HasFlag(May.Read) ? Answers.Refuse(problem) : Results.Conflict();
		}).Needs(May.Group).WithMetadata(new SizeLimit(GroupStore.MostOfOne));
		groups.MapPut("/{name}/closed", static (Visitor visitor, string name, int was, Guid? heard, Remark why) =>
			!why.IsSound ? Answers.Problems("It has to say what became of it.")
			: visitor.Game.Groups.Find(name) is null ? Results.NotFound()
			: Changed(visitor, name, visitor.Game.Groups.Close(name, was, visitor.Person?.Name, why.Text, heard))).Needs(May.Group);
		groups.MapDelete("/{name}", static (Visitor visitor, string name, int was, Guid? heard) =>
		{
			var (hindrance, problem) = visitor.Game.Pieces.Delete(name, was, visitor.Person?.Name, heard);
			return problem is null ? Changed(visitor, name, new Writing(null, hindrance)) : Answers.Refuse(problem);
		}).Needs(May.Group);
	}

	/// <param name="writing">What came of it, which has no group if that is gone.</param>
	private static IResult Changed(Visitor visitor, string name, Writing writing)
	{
		if (writing.Hindrance is not Hindrance.None)
			return writing.Hindrance switch
			{
				Hindrance.Unheard => Unheard,
				Hindrance.NoRoom => Answers.NoRoom,
				_ => Results.Conflict(),
			};
		visitor.Game.News.TellOfGroup(name);
		return writing.Group is { } group ? Results.Json(group) : Results.NoContent();
	}

	// Whoever has the key makes a file of it, under this name. What everybody has read is asked for under the other
	[GeneratedRegex(@"\A(?!read\z)[a-z0-9-]{1,80}\z")]
	private static partial Regex Name();
}
