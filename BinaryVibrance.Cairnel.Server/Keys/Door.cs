using BinaryVibrance.Cairnel.Server.Games;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Finds out who is calling, and lets them no further than their key goes, before anything of what they send is read.</summary>
internal static class Door
{
	public static void UseDoor(this WebApplication app, OwnerKey owner, GameShelf games)
	{
		app.Use((context, next) =>
		{
			var hash = Secret.HashIn(context.Request);
			var game = context.GetRouteValue("game") is string name ? games.Find(name) : null;
			var may = (owner.Is(hash) ? May.Own : May.Nothing) | (game?.Keys.MayOf(hash) ?? May.Nothing);
			context.Features.Set(new Visitor(may, games, game));
			return next(context);
		});
		app.UseRateLimiter();
		app.Use(static (context, next) =>
		{
			if (context.GetEndpoint() is not { } route || IsOpen(route, Visitor.Of(context).May))
				return next(context);
			// A game that isn't there is no different from one that the key doesn't fit, so nobody finds out which there are
			context.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return Task.CompletedTask;
		});
	}

	public static TRoute Needs<TRoute>(this TRoute route, May any) where TRoute : IEndpointConventionBuilder => route.WithMetadata(new Needs(any));

	// A route that forgot to say what it needs is shut to everybody
	private static bool IsOpen(Endpoint route, May may) => route.Metadata.GetMetadata<Needs>() is { Any: var any } && (any == May.Nothing || (may & any) != 0);
}
