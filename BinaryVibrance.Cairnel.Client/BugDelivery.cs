namespace BinaryVibrance.Cairnel.Client;

/// <summary>A bug report on its way, for the game to tell the player about.</summary>
public sealed class BugDelivery
{
	private volatile string? _number;
	private volatile BugState _state = BugState.Sending;

	/// <summary>What the bug report goes by until it has a number.</summary>
	public string Id { get; } = Client.Id.New();

	public BugState State => _state;

	/// <summary>The number that the server gave it, once it is there.</summary>
	public string? Number => _number;

	internal void Say(BugState state, string? number = null)
	{
		// The number first, so that nobody sees that it was sent and not as what
		_number = number;
		_state = state;
	}
}
