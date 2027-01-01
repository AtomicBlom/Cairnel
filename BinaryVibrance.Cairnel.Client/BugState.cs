namespace BinaryVibrance.Cairnel.Client;

/// <summary>What has become of a bug report.</summary>
public enum BugState
{
	/// <summary>It is on its way.</summary>
	Sending,

	/// <summary>The server has it.</summary>
	Sent,

	/// <summary>It couldn't be sent just now. It is tried again, the next time that the game is open if need be.</summary>
	Waiting,

	/// <summary>The server won't have it as it is. It stays here, and the next time that the game is open it is tried once more.</summary>
	Refused,

	/// <summary>It couldn't even be kept here.</summary>
	Lost,
}
