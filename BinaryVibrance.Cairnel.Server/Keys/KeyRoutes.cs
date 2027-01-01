using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What whoever runs a game can do with its keys.</summary>
internal static class KeyRoutes
{
	private const int LongestNote = 200;

	public static void MapKeys(this RouteGroupBuilder game)
	{
		var keys = game.MapGroup("/keys").Needs(May.Own | May.Run);
		keys.MapGet("", static (Visitor visitor, PeopleStore people) => visitor.Found is { } found
			? Results.Json(found.Keys.All().Select(key => new { key.Id, key.Kind, key.Made, key.Note, By = key.By is { } by ? people.Find(by)?.Name : null }))
			: Results.NotFound());
		keys.MapPost("", static (Visitor visitor, Wish wish) =>
		{
			if (visitor.Found is not { } found)
				return Results.NotFound();
			if (wish.Note is { Length: > LongestNote })
				return Answers.Problems($"A note is at most {LongestNote} long.");
			if (found.Keys.Make(wish.Kind, wish.Note, visitor.Person?.Id) is not var (kept, key))
				return Answers.Problems($"A game has at most {KeyRing.Most} keys. Delete one that nothing uses any more.");
			return Results.Json(new { kept.Id, kept.Kind, key }, statusCode: StatusCodes.Status201Created);
		});
		keys.MapDelete("/{id:int}", static (Visitor visitor, int id) => visitor.Found?.Keys.Delete(id) is true ? Results.NoContent() : Results.NotFound());
	}

	/// <summary>A key that somebody would like.</summary>
	private sealed record Wish(KeyKind Kind, string? Note = null);
}
