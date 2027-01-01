namespace BinaryVibrance.Cairnel.Client;

/// <summary>What a run, a session or a copy of the game goes by.</summary>
public static class Id
{
	/// <summary>A new one, which nothing else has.</summary>
	public static string New() => Guid.NewGuid().ToString("N");
}
