using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>What can be asked about what is settled. It is only ever changed by a yes to what was suggested about a question.</summary>
internal static class SettledRoutes
{
	public static void MapSettled(this RouteGroupBuilder game)
	{
		game.MapGet("/settled", static (Visitor visitor) => Results.Json(visitor.Game.Settled.Pages())).Needs(May.Read);
		game.MapGet("/settled/{name}", static (Visitor visitor, string name) => visitor.Game.Settled.Find(name) is { } page ? Results.Json(page) : Results.NotFound()).Needs(May.Read);
		game.MapPut("/settled/{name}/checked", static (Visitor visitor, string name, Checking what) =>
			visitor.Game.Settled.Find(what.Until) is null ? Answers.Problems("It has to name the last decision that was looked at.") : Changed(visitor, visitor.Game.Settled.Check(name, what.Until))).Needs(May.Suggest);
		game.MapGet("/decisions", static (Visitor visitor) => Results.Json(visitor.Game.Settled.Decisions().Select(static one => one with { Pages = [.. one.Pages.Select(static page => page.Short)] }))).Needs(May.Read);
		game.MapGet("/decisions/{number:int}", static (Visitor visitor, int number) => visitor.Game.Settled.Find(number) is { } decision ? Results.Json(decision) : Results.NotFound()).Needs(May.Read);
		game.MapPut("/decisions/{number:int}/built", static (Visitor visitor, int number, Remark how) =>
			!how.IsSound ? Answers.Problems("It has to say what made it so, such as the commit.") : Changed(visitor, visitor.Game.Settled.Build(number, new Built(DateTime.UtcNow, how.Text, visitor.Person?.Name)))).Needs(May.Sort | May.Group);
		game.MapDelete("/decisions/{number:int}/built", static (Visitor visitor, int number) => Changed(visitor, visitor.Game.Settled.Build(number, null))).Needs(May.Sort | May.Group);
	}

	private static IResult Changed<T>(Visitor visitor, T? what) where T : class
	{
		if (what is null)
			return Results.NotFound();
		visitor.Game.News.TellOfSettled();
		return Results.Json(what);
	}

	/// <param name="Until">The last decision that whoever says that a page still holds knew of.</param>
	internal sealed record Checking(int Until);
}
