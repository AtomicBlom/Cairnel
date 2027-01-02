using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>What can be asked about groups of bug reports.</summary>
internal static partial class GroupRoutes
{
	public static void MapGroups(this RouteGroupBuilder game)
	{
		var groups = game.MapGroup("/groups").WithMetadata(new SizeLimit(GroupStore.MostOfOne));
		groups.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Groups.All())).Needs(May.Read);
		groups.MapPut("/{name}", static async (HttpContext context, Visitor visitor, string name, int was) =>
		{
			if (!Name().IsMatch(name))
				return Answers.Problems("A group's name is made of a to z, 0 to 9 and hyphens, and is at most 80 long.");
			using var body = new StreamReader(context.Request.Body);
			var text = await body.ReadToEndAsync(context.RequestAborted);
			if (!visitor.Still(May.Group))
				return Results.Unauthorized();
			if (!visitor.Game.Groups.HasRoomFor(text))
				return Answers.NoRoom;
			if (visitor.Game.Groups.Put(name, was, text) is not { } group)
				return Results.Conflict();
			visitor.Game.News.TellOfGroup(name);
			return Results.Json(group);
		}).Needs(May.Group);
		groups.MapDelete("/{name}", static (Visitor visitor, string name, int was) =>
		{
			if (!visitor.Game.Groups.Delete(name, was))
				return Results.Conflict();
			visitor.Game.News.TellOfGroup(name);
			return Results.NoContent();
		}).Needs(May.Group);
	}

	// Whoever has the key makes a file of it, under this name
	[GeneratedRegex(@"\A[a-z0-9-]{1,80}\z")]
	private static partial Regex Name();
}
