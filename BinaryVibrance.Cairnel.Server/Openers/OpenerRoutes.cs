using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Openers;

/// <summary>What can be asked about what opens suggestions.</summary>
internal static class OpenerRoutes
{
	private const int Most = 20;

	public static void MapOpeners(this RouteGroupBuilder game)
	{
		game.MapGet("/openers", static (Visitor visitor) => Results.Json(visitor.Game.Openers.All)).Needs(May.Read);
		// Everybody who looks at the game is given these links to press, so they are never up to a program
		game.MapPut("/openers", static (Visitor visitor, IReadOnlyList<Opener?> all) =>
		{
			if (visitor.Found is not { } found)
				return Results.NotFound();
			if (all.Count > Most)
				return Answers.Problems($"A game can have {Most} of these.");
			if (all.Select(static one => one is null ? "There is nothing in one of them." : one.WhatIsWrong).OfType<string>().Distinct().ToList() is { Count: > 0 } wrong)
				return Answers.Problems(wrong);
			if (all.DistinctBy(static one => one!.Kind, StringComparer.Ordinal).Count() != all.Count)
				return Answers.Problems("Each kind of suggestion can only be opened by one.");
			found.Openers.Put([.. all.OfType<Opener>()]);
			return Results.Ok();
		}).Needs(May.Own | May.Run);
	}
}
