using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>Something that somebody wrote in the log, for whoever builds something.</summary>
/// <param name="From">Tells whoever wrote it from everybody else.</param>
/// <param name="Piece">The piece of work that it is about, if it is about one.</param>
/// <param name="By">Who wrote it, or null if it was a program.</param>
/// <param name="As">What that calls itself. Nobody vouches for that.</param>
/// <param name="IsOwners">Whether whoever wrote it runs the game.</param>
/// <param name="Over">That it doesn't go any more, if somebody has said so.</param>
public sealed record Entry(int Id, Entry.Sort Is, DateTime When, string Text, string From, string? Piece = null, string? By = null, string? As = null, bool IsOwners = false, Closing? Over = null)
{
	/// <summary>Whether it goes until somebody takes it back, and not only until those have read it that it was for.</summary>
	internal bool IsStanding => Is is Sort.Now or Sort.OnlyFixes && Over is null;

	/// <summary>Who is to read something.</summary>
	public enum Sort
	{
		/// <summary>Whoever builds one piece of work, or begins on it later.</summary>
		Piece,

		/// <summary>Whoever builds something at that moment.</summary>
		News,

		/// <summary>Whoever builds something, and whoever begins on anything, until it is taken back.</summary>
		Now,

		/// <summary>The same, and nothing of a plan is given out until it is taken back.</summary>
		OnlyFixes,
	}
}
