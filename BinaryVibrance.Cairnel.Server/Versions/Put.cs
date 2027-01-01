namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>What came of uploading a version.</summary>
public enum Put
{
	/// <summary>It is here now.</summary>
	New,

	/// <summary>It was here already.</summary>
	Same,

	/// <summary>There is one of that name with something else in it.</summary>
	Other,

	/// <summary>Something is wrong with it.</summary>
	Unsound,

	/// <summary>There is no room for it.</summary>
	Full,
}
