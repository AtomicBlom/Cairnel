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
		people.MapPost("", static async (Visitor visitor, PeopleStore people, GitHub gitHub, Guest guest, CancellationToken cancelled) =>
			await Invite(visitor, May.Own, people, gitHub, guest.Name, cancelled, person => Allow(visitor, people, person.Id, guest.IsOwner, guest.AddsGames))).Invites();
		people.MapPut("/{id:long}", static (Visitor visitor, PeopleStore people, long id, Allowed allowed) => Allow(visitor, people, id, allowed.IsOwner, allowed.AddsGames) ? Results.Ok() : Results.NotFound());
		people.MapDelete("/{id:long}", static (Visitor visitor, PeopleStore people, long id) =>
		{
			if (!people.Remove(id))
				return Results.NotFound();
			foreach (var game in visitor.Games.All())
				Dismiss(game, id);
			return Results.NoContent();
		});
	}

	public static void MapCrew(this RouteGroupBuilder game)
	{
		var crew = game.MapGroup("/people").Needs(May.Own | May.Run);
		crew.MapGet("", static (Visitor visitor) => visitor.Found is { } found
			? Results.Json(found.Crew.All().OrderBy(static one => one.Person.Name, StringComparer.OrdinalIgnoreCase)
				.Select(static one => new { one.Person.Id, one.Person.Name, one.Role, HasBeenIn = one.Person.LastIn is not null }))
			: Results.NotFound());
		crew.MapPost("", static async (Visitor visitor, PeopleStore people, GitHub gitHub, Recruit recruit, CancellationToken cancelled) => visitor.Found is { } found
			? await Invite(visitor, May.Own | May.Run, people, gitHub, recruit.Name, cancelled, person => Put(visitor, found, person, recruit.Role))
			: Results.NotFound()).Invites();
		crew.MapPut("/{id:long}", static (Visitor visitor, long id, Duty duty) =>
		{
			if (visitor.Found is not { } found || found.Crew.All().FirstOrDefault(one => one.Person.Id == id).Person is not { } person)
				return Results.NotFound();
			Put(visitor, found, person, duty.Role);
			return Results.Ok();
		});
		crew.MapDelete("/{id:long}", static (Visitor visitor, long id) => visitor.Found is { } found && Dismiss(found, id) ? Results.NoContent() : Results.NotFound());
	}

	/// <returns>Whether there is such a person.</returns>
	private static bool Allow(Visitor visitor, PeopleStore people, long id, bool isOwner, bool addsGames)
	{
		if (!people.Allow(id, isOwner, addsGames))
			return false;
		// Whoever has the server can make keys of every game, and knows them for as long as they work
		if (people.Find(id) is { IsOwner: false } person)
			foreach (var game in visitor.Games.All().Where(game => game.Crew.RoleOf(person) != Role.Run))
				game.Keys.DeleteThoseOf(id);
		return true;
	}

	private static void Put(Visitor visitor, Game game, Person person, Role role)
	{
		// Whoever has the server runs a game only for as long as nobody else does, and would lose it by giving it to somebody to run as well
		if (role == Role.Run && visitor.Person is { } self && game.Crew.RoleOf(self) is { } own)
			game.Crew.Put(self, own);
		game.Crew.Put(person, role);
		if (role != Role.Run)
			game.Keys.DeleteThoseOf(person.Id);
	}

	/// <returns>Whether they had anything to do with the game.</returns>
	private static bool Dismiss(Game game, long id)
	{
		var was = game.Crew.Remove(id);
		game.Keys.DeleteThoseOf(id);
		return was;
	}

	// They are kept by their number, as somebody else can have the name one day
	private static async Task<IResult> Invite(Visitor visitor, May any, PeopleStore people, GitHub gitHub, string name, CancellationToken cancelled, Action<Person> then)
	{
		try
		{
			if (await gitHub.Find(name, cancelled) is not { } account)
				return Answers.Problems("Nobody on GitHub is called that.");
			// That took a while, and they may have been removed in the meantime
			if ((visitor.May & any) == 0)
				return Results.Unauthorized();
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
