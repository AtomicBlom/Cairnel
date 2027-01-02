namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>What came of changing a group.</summary>
/// <param name="Group">It as it is now, or null if nothing was changed.</param>
/// <param name="Hindrance">Why it wasn't.</param>
public readonly record struct Writing(SharedGroup? Group, Hindrance Hindrance = Hindrance.None);

/// <summary>Why a group wasn't changed.</summary>
public enum Hindrance
{
	None,

	/// <summary>Somebody else has changed it first.</summary>
	Outdated,

	/// <summary>Somebody has said something about it that nobody has done anything about, and a program would throw that away.</summary>
	Unheard,

	/// <summary>There is no room for it.</summary>
	NoRoom,
}
