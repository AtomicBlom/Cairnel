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

	/// <summary>Register games, make the keys of all of them, and say who may sign in.</summary>
	Own = 16,

	/// <summary>See which games there are for them, as whoever has signed in may.</summary>
	Enter = 32,

	/// <summary>Register games of their own.</summary>
	Add = 64,

	/// <summary>Make the keys of a game, and say who has to do with it.</summary>
	Run = 128,

	/// <summary>Have what they send be taken for that of whoever makes the game.</summary>
	Vouch = 256,

	/// <summary>Say that a bug report from somebody else is to be dealt with.</summary>
	Confirm = 512,
}
