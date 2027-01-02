using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Plans;

/// <summary>
/// What can be asked about plans. Whoever may suggest writes down which parts there are, but what a part says is only ever changed by a yes to what was
/// suggested about a question.
/// </summary>
internal static class PlanRoutes
{
	public static void MapPlans(this RouteGroupBuilder game)
	{
		var plans = game.MapGroup("/plans");
		plans.MapGet("", static (Visitor visitor) =>
		{
			var asking = visitor.Game.Questions.Asking();
			return Results.Json(visitor.Game.Plans.All().Select(plan => SeenPlan.Of(plan, visitor.Game, asking)));
		}).Needs(May.Read);
		plans.MapGet("/{plan}", static (Visitor visitor, string plan) => visitor.Game.Plans.Find(plan) is { } there ? See(visitor.Game, there) : Results.NotFound()).Needs(May.Read);
		plans.MapPut("/{plan}", static (Visitor visitor, string plan, PlanChange what) =>
			!SettledPage.IsName(plan) ? Answers.Problems("A plan's name is made of a to z, 0 to 9 and hyphens, and is at most 80 long.")
			: !what.IsSound ? Answers.Problems("It has to have a title and say what it is for, and its parts have names and titles, as the documentation says.")
			: Changed(visitor, visitor.Game.Plans.Change(plan, what, visitor.Person?.Name, Asked(visitor.Game)), what.Was == 0 ? StatusCodes.Status201Created : StatusCodes.Status200OK)).Needs(May.Suggest);
		plans.MapPut("/{plan}/closed", static (Visitor visitor, string plan, Remark why) =>
			!why.IsSound ? Answers.Problems("It has to say what came of it.")
			: Changed(visitor, visitor.Game.Plans.Close(plan, visitor.Person?.Name, why.Text, Asked(visitor.Game)))).Needs(May.Suggest);
		plans.MapDelete("/{plan}/closed", static (Visitor visitor, string plan) => Changed(visitor, (visitor.Game.Plans.Open(plan), null))).Needs(May.Suggest);
		plans.MapDelete("/{plan}", static (Visitor visitor, string plan) =>
		{
			if (visitor.Game.Plans.Delete(plan, Asked(visitor.Game)) is not { } isGone)
				return Results.NotFound();
			if (!isGone)
				return Answers.Refuse("Something was agreed about it, or somebody has been asked to. Close it instead.");
			visitor.Game.News.TellOfPlan(plan);
			return Results.NoContent();
		}).Needs(May.Delete);
		plans.MapPut("/{plan}/parts/{part}/checked", static (Visitor visitor, string plan, string part, SettledRoutes.Checking what) =>
		{
			if (visitor.Game.Settled.Find(what.Until) is null)
				return Answers.Problems("It has to name the last decision that was looked at.");
			if (visitor.Game.Plans.Find(plan) is not { } there || visitor.Game.Settled.Check($"{plan}/{part}", what.Until) is null)
				return Results.NotFound();
			visitor.Game.News.TellOfPlan(plan);
			return See(visitor.Game, there);
		}).Needs(May.Suggest);
	}

	private static HashSet<string> Asked(Game game) => [.. game.Questions.Asking().Where(static page => page.Any(static one => one.IsSuggested)).Select(static page => page.Key)];

	private static IResult See(Game game, Plan plan, int status = StatusCodes.Status200OK) => Results.Json(SeenPlan.Of(plan, game, game.Questions.Asking()), statusCode: status);

	/// <param name="what">It as it is now, or why it isn't any different, or neither if it isn't there.</param>
	private static IResult Changed(Visitor visitor, (Plan? Plan, string? Problem) what, int status = StatusCodes.Status200OK)
	{
		if (what.Plan is not { } plan)
			return what.Problem is { } problem ? Answers.Refuse(problem) : Results.NotFound();
		visitor.Game.News.TellOfPlan(plan.Name);
		return See(visitor.Game, plan, status);
	}
}
