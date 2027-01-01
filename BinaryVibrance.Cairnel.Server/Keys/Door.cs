using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Finds out who is calling, and lets them no further than their key goes, before anything of what they send is read.</summary>
internal static class Door
{
	public static void UseDoor(this WebApplication app, OwnerKey owner, PeopleStore people, GameShelf games)
	{
		app.Use(async (context, next) =>
		{
			Callers.SetScheme(context);
			var game = context.GetRouteValue("game") is string name ? games.Find(name) : null;
			context.Features.Set(await WhoIs(context, game));
			await next(context);
		});
		app.UseRateLimiter();
		// Somebody who comes back from GitHub goes no further than this, and is counted like everybody else
		app.UseAuthentication();
		app.Use(static (context, next) =>
		{
			if (context.GetEndpoint() is not { } route || IsOpen(route, Visitor.Of(context).May))
				return next(context);
			// A game that isn't there is no different from one that the key doesn't fit, so nobody finds out which there are
			context.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return Task.CompletedTask;
		});

		async Task<Visitor> WhoIs(HttpContext context, Game? game)
		{
			// A key says all that there is to know, whoever has it
			if (context.Request.Headers.Authorization.Count == 0 && await SignIn.WhoIs(context, people) is { } person)
				return new Visitor($"person {person.Id}", person.May | (game?.Crew.RoleOf(person)?.May ?? May.Nothing), games, game, person);
			var hash = Secret.HashIn(context.Request);
			return new Visitor($"key {Convert.ToHexStringLower(hash)}", (owner.Is(hash) ? May.Own : May.Nothing) | (game?.Keys.MayOf(hash) ?? May.Nothing), games, game, Person: null);
		}
	}

	public static TRoute Needs<TRoute>(this TRoute route, May any) where TRoute : IEndpointConventionBuilder => route.WithMetadata(new Needs(any));

	// A route that forgot to say what it needs is shut to everybody
	private static bool IsOpen(Endpoint route, May may) => route.Metadata.GetMetadata<Needs>() is { Any: var any } && (any == May.Nothing || (may & any) != 0);
}
