namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What a key of a game is for, in one word that stands for some <see cref="Scope"/>s. A key can also have just those that it needs.</summary>
public enum KeyKind
{
	/// <summary>Goes out in the game, so anybody can find it.</summary>
	Send,

	/// <summary>The same, for the computers of whoever makes the game and nobody else's: what comes with it is taken for theirs.</summary>
	Trusted,

	/// <summary>For where versions of the game are made.</summary>
	Version,

	/// <summary>For looking.</summary>
	Read,

	/// <summary>For looking, and for dealing with what came.</summary>
	Work,
}
