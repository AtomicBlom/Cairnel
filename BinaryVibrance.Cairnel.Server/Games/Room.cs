namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>How much of each thing a game may have here, in megabytes. Once it is full it takes no more, rather than lose what is there.</summary>
public sealed record Room(int Bugs = 2048, int Sessions = 512, int Recordings = 1024, int Files = 512)
{
	public static long Bytes(int megabytes) => (long)megabytes << 20;
}
