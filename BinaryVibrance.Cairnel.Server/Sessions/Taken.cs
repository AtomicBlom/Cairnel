namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>What came of sending some lines of a session.</summary>
public enum Taken
{
	/// <summary>They are here.</summary>
	Kept,

	/// <summary>They don't follow on from what is here already.</summary>
	OutOfPlace,

	/// <summary>No game sends that.</summary>
	Unsound,

	/// <summary>The session goes on for longer than any does.</summary>
	TooLong,

	/// <summary>There is no room for them.</summary>
	Full,

	/// <summary>The session is of whoever makes the game, and the key that they came with isn't.</summary>
	NotTheirs,

	/// <summary>Their sender may send nothing any more.</summary>
	TurnedAway,
}
