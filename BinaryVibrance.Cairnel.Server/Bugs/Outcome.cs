namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Whether what a bug report says is so.</summary>
public enum Outcome
{
	/// <summary>It happened again.</summary>
	Seen,

	/// <summary>It didn't.</summary>
	NotSeen,

	/// <summary>That can't be told by trying it, such as with a wish.</summary>
	Unclear,
}
