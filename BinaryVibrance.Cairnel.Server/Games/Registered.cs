namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>What came of registering a game.</summary>
public enum Registered
{
	Yes,

	/// <summary>There is one of that name.</summary>
	Taken,

	/// <summary>Whoever asked has as many as anybody may.</summary>
	TooMany,
}
