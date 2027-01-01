namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What the owner can do with the keys of a game.</summary>
internal static class KeyRoutes
{
	public static void MapKeys(this RouteGroupBuilder game)
	{
		var keys = game.MapGroup("/keys").Needs(May.Own | May.Run);
		keys.MapGet("", static (Visitor visitor) => visitor.Found is { } found
			? Results.Json(found.Keys.All().Select(static key => new { key.Id, key.Kind, key.Made, key.Note }))
			: Results.NotFound());
		keys.MapPost("", static (Visitor visitor, Wish wish) =>
		{
			if (visitor.Found is not { } found)
				return Results.NotFound();
			var (kept, key) = found.Keys.Make(wish.Kind, wish.Note);
			return Results.Json(new { kept.Id, kept.Kind, key }, statusCode: StatusCodes.Status201Created);
		});
		keys.MapDelete("/{id:int}", static (Visitor visitor, int id) => visitor.Found?.Keys.Delete(id) is true ? Results.NoContent() : Results.NotFound());
	}

	/// <summary>A key that the owner would like.</summary>
	private sealed record Wish(KeyKind Kind, string? Note = null);
}
