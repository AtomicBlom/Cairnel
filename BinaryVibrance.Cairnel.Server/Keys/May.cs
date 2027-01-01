namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What a caller may do.</summary>
[Flags]
public enum May
{
	/// <summary>What anybody may, without a key.</summary>
	Nothing = 0,

	/// <summary>Send sessions and bug reports, and have what a copy of the game sent be deleted.</summary>
	Send = 1,

	/// <summary>Upload versions.</summary>
	Describe = 2,

	/// <summary>Read everything of a game.</summary>
	Read = 4,

	/// <summary>Deal with bug reports, and delete sessions.</summary>
	Work = 8,

	/// <summary>Register games, and make their keys.</summary>
	Own = 16,
}
