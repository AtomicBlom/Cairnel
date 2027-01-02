namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>One thing that a key of a game lets a program do. A key has as many as it needs, but for those that mustn't go together.</summary>
public enum Scope
{
	/// <summary>Send sessions and bug reports, as anybody who has the game.</summary>
	Send,

	/// <summary>The same as whoever makes the game, and answer for them what programs suggest.</summary>
	Trusted,

	/// <summary>Upload versions.</summary>
	Version,

	/// <summary>Read everything.</summary>
	Read,

	/// <summary>Report what a program found by itself, which then waits for whoever runs the game.</summary>
	Report,

	/// <summary>Say what bug reports are about, what came of trying or fixing them, and that they have been dealt with.</summary>
	Sort,

	/// <summary>Suggest what to do about bug reports, and talk about them.</summary>
	Suggest,

	/// <summary>Write the groups that bug reports are fixed in.</summary>
	Group,

	/// <summary>Delete sessions, and bug reports that somebody vouches for.</summary>
	Delete,
}
