using System.Reflection;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Who is calling, as far as their key or their having signed in tells.</summary>
/// <param name="Name">Tells one from another, to count by.</param>
/// <param name="Now">What they may do, asked each time, as somebody can be shown the door while their request is still coming in.</param>
/// <param name="Found">The game that they ask about, if there is one.</param>
/// <param name="Person">Who it is, if they have signed in.</param>
/// <param name="Key">The game's key that they came with, if they did.</param>
internal sealed record Visitor(string Name, Func<May> Now, GameShelf Games, Game? Found, Person? Person = null, KeptKey? Key = null)
{
	/// <summary>What they may do with the game that they ask about, as it is at this moment.</summary>
	public May May => Now();

	/// <summary>The game that they ask about. A route that needs a key of a game has one.</summary>
	public Game Game => Found ?? throw new InvalidOperationException("Nobody has a key to a game that isn't there.");

	/// <summary>Whether it could be anybody, as all that they have is the key that is in the game, if that.</summary>
	public bool IsStranger => (May & ~May.Send) == 0;

	/// <summary>Whether they have the key that speaks for whoever makes the game.</summary>
	public bool IsTrusted => Person is null && May.HasFlag(May.Vouch);

	/// <summary>Whether it is for them to say what is done about a bug report, which it never is for a program that deals with them.</summary>
	public bool Decides => IsTrusted || (Person is not null && May.HasFlag(May.Confirm));

	/// <summary>
	/// Whether they may still do any of that. A route that reads what it is sent by itself asks once it has it all, as somebody can be shown the door while
	/// it is coming in.
	/// </summary>
	public bool Still(May any) => (May & any) != 0;

	/// <summary>What is said of whatever they send.</summary>
	public Sender Sender => new(Key?.Id ?? throw new InvalidOperationException("Nobody sends anything without a key."), May.HasFlag(May.Vouch), May.HasFlag(May.Report));

	/// <summary>Lets a route ask for it, as the door has put it with the request.</summary>
	public static ValueTask<Visitor?> BindAsync(HttpContext context, ParameterInfo _) => new(Of(context));

	public static Visitor Of(HttpContext context) => context.Features.Get<Visitor>() ?? throw new InvalidOperationException("Nobody comes in but by the door.");
}
