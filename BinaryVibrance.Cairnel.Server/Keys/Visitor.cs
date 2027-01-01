using System.Reflection;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Who is calling, as far as their key or their having signed in tells.</summary>
/// <param name="Name">Tells one from another, to count by.</param>
/// <param name="May">What they may do with the game that they ask about.</param>
/// <param name="Found">That game, if there is one.</param>
/// <param name="Person">Who it is, if they have signed in.</param>
internal sealed record Visitor(string Name, May May, GameShelf Games, Game? Found, Person? Person)
{
	/// <summary>The game that they ask about. A route that needs a key of a game has one.</summary>
	public Game Game => Found ?? throw new InvalidOperationException("Nobody has a key to a game that isn't there.");

	/// <summary>Lets a route ask for it, as the door has put it with the request.</summary>
	public static ValueTask<Visitor?> BindAsync(HttpContext context, ParameterInfo _) => new(Of(context));

	public static Visitor Of(HttpContext context) => context.Features.Get<Visitor>() ?? throw new InvalidOperationException("Nobody comes in but by the door.");
}
