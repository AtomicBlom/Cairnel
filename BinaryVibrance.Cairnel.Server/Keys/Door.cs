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
				return new Visitor($"person {person.Id}", () => people.Again(person) is { } now ? now.May | (game?.Crew.RoleOf(now)?.May ?? May.Nothing) : May.Nothing, games, game, person);
			var hash = Secret.HashIn(context.Request);
			var its = owner.Is(hash) ? May.Own : May.Nothing;
			return new Visitor($"key {Convert.ToHexStringLower(hash)}", () => its | (game?.Keys.Find(hash)?.Kind.May ?? May.Nothing), games, game, Key: game?.Keys.Find(hash));
		}
	}

	/// <summary>
	/// Say what a caller has to be allowed. That is looked at before anything of what they send is read, and again once it is all there, as they can take
	/// their time over it.
	/// </summary>
	public static TRoute Needs<TRoute>(this TRoute route, May any) where TRoute : IEndpointConventionBuilder => route.WithMetadata(new Needs(any))
		.AddEndpointFilter((context, next) => any == May.Nothing || (Visitor.Of(context.HttpContext).May & any) != 0 ? next(context) : new ValueTask<object?>(Results.Unauthorized()));

	// A route that forgot to say what it needs is shut to everybody
	private static bool IsOpen(Endpoint route, May may) => route.Metadata.GetMetadata<Needs>() is { Any: var any } && (any == May.Nothing || (may & any) != 0);
}
