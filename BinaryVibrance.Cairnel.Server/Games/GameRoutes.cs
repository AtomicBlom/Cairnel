using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>What the owner can do with games.</summary>
internal static class GameRoutes
{
	public static void MapGames(this WebApplication app)
	{
		var games = app.MapGroup("/games").Needs(May.Own);
		games.MapGet("", static (Visitor visitor) => Results.Json(visitor.Games.All().Select(static game => new { game.Name, game.Settings.Title, Room = game.Settings.Room ?? new Room() })));
		games.MapPut("/{game}", static (Visitor visitor, string game, GameSettings settings) => visitor.Games.Put(game, settings) switch
		{
			true => Results.StatusCode(StatusCodes.Status201Created),
			false => Results.Ok(),
			null => Answers.Problems("A game's name is made of a to z, 0 to 9 and hyphens, begins with a letter, and is 2 to 40 long."),
		});
	}
}
