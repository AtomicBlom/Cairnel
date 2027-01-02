using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>What can be asked about groups of bug reports.</summary>
internal static partial class GroupRoutes
{
	public static void MapGroups(this RouteGroupBuilder game)
	{
		var groups = game.MapGroup("/groups");
		new TalkRoutes<string, SharedGroup>(static game => game.Groups, static game => game.ReadGroups, static (news, name) => news.TellOfGroup(name)).Map(groups, "/{topic}");
		groups.MapGet("", static (Visitor visitor, bool all = false) => Results.Json(visitor.Game.Groups.All(all))).Needs(May.Read);
		groups.MapGet("/{name}", static (Visitor visitor, string name) => visitor.Game.Groups.Find(name) is { } group ? Results.Json(group) : Results.NotFound()).Needs(May.Read);
		groups.MapPut("/{name}", static async (HttpContext context, Visitor visitor, string name, int was, bool heard = false) =>
		{
			if (!Name().IsMatch(name))
				return Answers.Problems("A group's name is made of a to z, 0 to 9 and hyphens, and is at most 80 long. It can't be \"read\".");
			using var body = new StreamReader(context.Request.Body);
			var text = await body.ReadToEndAsync(context.RequestAborted);
			if (!visitor.Still(May.Work))
				return Results.Unauthorized();
			if (!visitor.Game.Groups.MakeRoom(text.Length))
				return Answers.NoRoom;
			return Changed(visitor, name, visitor.Game.Groups.Put(name, was, text, visitor.Person?.Name, heard));
		}).Needs(May.Work).WithMetadata(new SizeLimit(GroupStore.MostOfOne));
		groups.MapPut("/{name}/closed", static (Visitor visitor, string name, int was, Remark why) =>
			!why.IsSound ? Answers.Problems("It has to say what became of it.")
			: visitor.Game.Groups.Find(name) is null ? Results.NotFound()
			: Changed(visitor, name, visitor.Game.Groups.Close(name, was, visitor.Person?.Name, why.Text))).Needs(May.Work);
		groups.MapDelete("/{name}", static (Visitor visitor, string name, int was) =>
		{
			if (!visitor.Game.Groups.Delete(name, was))
				return Results.Conflict();
			visitor.Game.News.TellOfGroup(name);
			return Results.NoContent();
		}).Needs(May.Work);
	}

	/// <param name="group">It as it is now, or null if somebody else was faster.</param>
	private static IResult Changed(Visitor visitor, string name, SharedGroup? group)
	{
		if (group is null)
			return Results.Conflict();
		visitor.Game.News.TellOfGroup(name);
		return Results.Json(group);
	}

	// Whoever has the key makes a file of it, under this name. What everybody has read is asked for under the other
	[GeneratedRegex(@"\A(?!read\z)[a-z0-9-]{1,80}\z")]
	private static partial Regex Name();
}
