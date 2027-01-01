namespace BinaryVibrance.Cairnel.Client;

/// <summary>What is unusual about how a game records and sends.</summary>
public sealed record CairnelOptions
{
	/// <summary>Whether it is one of the computers that the game is made on, so that whoever makes it can be told apart from players.</summary>
	public bool IsOurs { get; init; }

	/// <summary>Raise it when more is recorded than players were told of. Whoever agreed is then asked again, and a no stays one.</summary>
	public int Terms { get; init; } = 1;

	/// <summary>How often what happened is put in the storage. A crash loses no more than that.</summary>
	public TimeSpan Keep { get; init; } = TimeSpan.FromSeconds(1);

	/// <summary>How often it is sent.</summary>
	public TimeSpan Send { get; init; } = TimeSpan.FromSeconds(15);

	/// <summary>How long closing the game may take for the last of it. What is left then goes the next time.</summary>
	public TimeSpan LastWords { get; init; } = TimeSpan.FromSeconds(2);
}
