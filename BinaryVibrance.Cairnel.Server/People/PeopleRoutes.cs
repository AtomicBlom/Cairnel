using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Who may sign in, and what each of them has to do with a game.</summary>
internal static class PeopleRoutes
{
	public static void MapPeople(this WebApplication app)
	{
		var people = app.MapGroup("/people").Needs(May.Own);
		people.MapGet("", static (Visitor visitor, PeopleStore people) => Results.Json(people.All().Select(person =>
		{
			var theirs = visitor.Games.All().Where(game => game.Crew.RoleOf(person) == Role.Run).ToList();
			return new { person.Id, person.Name, person.IsOwner, person.AddsGames, person.LastIn, Games = theirs.Count, Length = theirs.Sum(static game => game.Length) };
		})));
		people.MapPost("", static async (PeopleStore people, GitHub gitHub, Guest guest, CancellationToken cancelled) =>
			await Invite(people, gitHub, guest.Name, cancelled, person => people.Allow(person.Id, guest.IsOwner, guest.AddsGames)));
		people.MapPut("/{id:long}", static (PeopleStore people, long id, Allowed allowed) => people.Allow(id, allowed.IsOwner, allowed.AddsGames) ? Results.Ok() : Results.NotFound());
		people.MapDelete("/{id:long}", static (Visitor visitor, PeopleStore people, long id) =>
		{
			if (!people.Remove(id))
				return Results.NotFound();
			// Or they would have it all back if they were ever invited again
			foreach (var game in visitor.Games.All())
				game.Crew.Remove(id);
			return Results.NoContent();
		});
	}

	public static void MapCrew(this RouteGroupBuilder game)
	{
		var crew = game.MapGroup("/people").Needs(May.Own | May.Run);
		crew.MapGet("", static (Visitor visitor, PeopleStore people) => visitor.Found is { } found
			? Results.Json(found.Crew.All().Select(member => (Person: people.Find(member.Id), member.Role)).Where(static one => one.Person is not null)
				.OrderBy(static one => one.Person!.Name, StringComparer.OrdinalIgnoreCase).Select(static one => new { one.Person!.Id, one.Person.Name, one.Role, one.Person.LastIn }))
			: Results.NotFound());
		crew.MapPost("", static async (Visitor visitor, PeopleStore people, GitHub gitHub, Recruit recruit, CancellationToken cancelled) => visitor.Found is { } found
			? await Invite(people, gitHub, recruit.Name, cancelled, person => Put(visitor, found, person.Id, recruit.Role))
			: Results.NotFound());
		crew.MapPut("/{id:long}", static (Visitor visitor, long id, Duty duty) =>
		{
			if (visitor.Found is not { } found || !found.Crew.Has(id))
				return Results.NotFound();
			Put(visitor, found, id, duty.Role);
			return Results.Ok();
		});
		crew.MapDelete("/{id:long}", static (Visitor visitor, long id) => visitor.Found?.Crew.Remove(id) is true ? Results.NoContent() : Results.NotFound());
	}

	private static void Put(Visitor visitor, Game game, long id, Role role)
	{
		// Whoever has the server runs a game only for as long as nobody else does, and would lose it by giving it to somebody to run as well
		if (visitor.Person is { } self && game.Crew.RoleOf(self) is { } own)
			game.Crew.Put(self.Id, own);
		game.Crew.Put(id, role);
	}

	// They are kept by their number, as somebody else can have the name one day
	private static async Task<IResult> Invite(PeopleStore people, GitHub gitHub, string name, CancellationToken cancelled, Action<Person> then)
	{
		try
		{
			if (await gitHub.Find(name, cancelled) is not { } account)
				return Answers.Problems("Nobody on GitHub is called that.");
			var person = people.Invite(account);
			then(person);
			return Results.Json(new { person.Id, person.Name }, statusCode: StatusCodes.Status201Created);
		}
		catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !cancelled.IsCancellationRequested))
		{
			return Results.Json(new { problems = (string[])["GitHub doesn't answer just now."] }, statusCode: StatusCodes.Status502BadGateway);
		}
	}

	/// <summary>Somebody to let in.</summary>
	/// <param name="Name">What they are called on GitHub.</param>
	private sealed record Guest(string Name, bool IsOwner = false, bool AddsGames = false);

	private sealed record Allowed(bool IsOwner = false, bool AddsGames = false);

	/// <summary>Somebody who is to have something to do with a game.</summary>
	/// <param name="Name">What they are called on GitHub.</param>
	private sealed record Recruit(string Name, Role Role);

	private sealed record Duty(Role Role);
}
