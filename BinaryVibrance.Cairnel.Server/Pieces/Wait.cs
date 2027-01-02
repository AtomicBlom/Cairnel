namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>Something that keeps anybody from beginning on a piece of work.</summary>
/// <param name="Text">What it is, in a sentence.</param>
/// <param name="What">The name or the number of what it waits for, if that has one.</param>
/// <param name="Until">When it is over by itself, if it ever is.</param>
internal sealed record Wait(Wait.Sort For, string Text, string? What = null, DateTime? Until = null)
{
	internal enum Sort
	{
		/// <summary>Somebody has said something about it that nobody has done anything about.</summary>
		Said,

		/// <summary>Whoever runs the game has to decide something about it.</summary>
		Answer,

		/// <summary>A question has to be settled.</summary>
		Question,

		/// <summary>There has to be a yes to a part of a plan.</summary>
		Part,

		/// <summary>Another piece has to be in first.</summary>
		Piece,

		/// <summary>Somebody else is changing what only one may change at a time.</summary>
		Alone,

		/// <summary>The computer doesn't have what it needs, or none has.</summary>
		Needs,

		/// <summary>Only fixes are given out for now.</summary>
		Fixes,

		/// <summary>It was only just made ready, and more may still belong to it.</summary>
		Time,
	}
}
