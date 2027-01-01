using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>What can be done with games as such: by whoever has the server, and by people with their own.</summary>
internal static class GameRoutes
{
	// Each may fill its room, and all of them are on one disk
	private const int MostOfOnePerson = 10;

	public static void MapGames(this WebApplication app)
	{
		app.MapGet("/games", static (Visitor visitor) => Results.Json(visitor.Games.All()
			.Select(game => (Game: game, Role: visitor.Person is { } person ? game.Crew.RoleOf(person) : null))
			.Where(one => visitor.May.HasFlag(May.Own) || one.Role is not null)
			.Select(static one => new { one.Game.Name, one.Game.Settings.Title, Room = one.Game.Settings.Room ?? new Room(), one.Role, Bugs = one.Game.Bugs.All().Count, Played = one.Game.Sessions.Played, one.Game.Length }))).Needs(May.Own | May.Enter);

		app.MapPut("/games/{game}", static (Visitor visitor, string game, GameSettings settings) =>
		{
			var isOwner = visitor.May.HasFlag(May.Own);
			if (!GameShelf.IsName(game))
				return Answers.Problems("A game's name is made of a to z, 0 to 9 and hyphens, begins with a letter, and is 2 to 40 long.");
			if (!isOwner && settings.Room is not null && settings.Room != visitor.Found?.Settings.Room)
				return Answers.Problems("How much room a game has is up to whoever runs the server.");
			if (visitor.Found is not { } there)
			{
				if (!isOwner && visitor.Games.All().Count(one => one.Crew.RoleOf(visitor.Person!) == Role.Run) >= MostOfOnePerson)
					return Answers.Problems($"Nobody may run more than {MostOfOnePerson} games.");
				return visitor.Games.Add(game, settings, visitor.Person) ? Results.StatusCode(StatusCodes.Status201Created) : Results.Conflict();
			}
			if ((visitor.May & (May.Own | May.Run)) == 0)
				return Results.Conflict();
			there.Settings = isOwner ? settings : settings with { Room = there.Settings.Room };
			return Results.Ok();
		}).Needs(May.Own | May.Add | May.Run);
	}
}
