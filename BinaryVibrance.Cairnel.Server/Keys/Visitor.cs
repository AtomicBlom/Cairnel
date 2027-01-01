using System.Reflection;
using BinaryVibrance.Cairnel.Server.Games;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Who is calling, as far as their key tells.</summary>
/// <param name="May">What they may do with the game that they ask about.</param>
/// <param name="Found">That game, if there is one.</param>
internal sealed record Visitor(May May, GameShelf Games, Game? Found)
{
	/// <summary>The game that they ask about. A route that needs a key of a game has one.</summary>
	public Game Game => Found ?? throw new InvalidOperationException("Nobody has a key to a game that isn't there.");

	/// <summary>Lets a route ask for it, as the door has put it with the request.</summary>
	public static ValueTask<Visitor?> BindAsync(HttpContext context, ParameterInfo _) => new(Of(context));

	public static Visitor Of(HttpContext context) => context.Features.Get<Visitor>() ?? throw new InvalidOperationException("Nobody comes in but by the door.");
}
