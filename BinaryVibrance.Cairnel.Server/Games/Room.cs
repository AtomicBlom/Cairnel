namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>How much of each thing a game may have here, in megabytes. Once it is full it takes no more, rather than lose what is there.</summary>
public sealed record Room(int Bugs = 2048, int Sessions = 512, int Recordings = 1024, int Files = 512, int Pictures = 256)
{
	public static long Bytes(int megabytes) => (long)megabytes << 20;

	/// <summary>
	/// What may be filled of something by strangers. The rest is kept for whoever makes the game, so that somebody who fills it up on purpose doesn't shut
	/// them out.
	/// </summary>
	public static long ForStrangers(long most) => most / 4 * 3;

	/// <summary>What may be filled of something by what programs found that nobody vouches for, which leaves most of what strangers may fill to them.</summary>
	public static long ForPrograms(long most) => most / 4;
}
