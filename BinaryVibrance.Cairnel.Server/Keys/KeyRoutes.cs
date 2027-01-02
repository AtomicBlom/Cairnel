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
			? Results.Json(found.Keys.All().Select(key => new { key.Id, key.Kind, Scopes = key.All, key.Made, key.Note, By = key.By is { } by ? people.Find(by)?.Name : null }))
			: Results.NotFound());
		keys.MapPost("", static (Visitor visitor, Wish wish) =>
		{
			if (visitor.Found is not { } found)
				return Results.NotFound();
			if (wish.Objection is { } objection)
				return Answers.Problems(objection);
			if (found.Keys.Make(wish.Kind, wish.Scopes is { } scopes ? [.. scopes.Distinct().Order()] : null, wish.Note, visitor.Person?.Id) is not var (kept, key))
				return Answers.Problems($"A game has at most {KeyRing.Most} keys. Delete one that nothing uses any more.");
			return Results.Json(new { kept.Id, kept.Kind, Scopes = kept.All, key }, statusCode: StatusCodes.Status201Created);
		});
		keys.MapDelete("/{id:int}", static (Visitor visitor, int id) => visitor.Found?.Keys.Delete(id) is true ? Results.NoContent() : Results.NotFound());
	}

	/// <summary>A key that somebody would like, of a kind or with scopes of its own.</summary>
	private sealed record Wish(KeyKind? Kind = null, IReadOnlyList<Scope>? Scopes = null, string? Note = null)
	{
		public string? Objection => Kind is null == Scopes is null ? "A key has either a kind or scopes." : Note is { Length: > LongestNote } ? $"A note is at most {LongestNote} long." : Scopes?.Objection;
	}
}
