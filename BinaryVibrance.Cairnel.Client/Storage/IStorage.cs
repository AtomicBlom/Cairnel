namespace BinaryVibrance.Cairnel.Client.Storage;

/// <summary>
/// Where a game keeps what it hasn't sent yet, and what the player answered, from one time that it is open to the next. On a
/// computer or a phone that is a <see cref="FolderStorage"/>. In a browser it is whatever the game keeps its saves in. Any thread
/// may call it, and an <see cref="IOException"/> says that something can't be kept.
/// </summary>
public interface IStorage
{
	/// <summary>The names of everything that is there.</summary>
	IReadOnlyList<string> All();

	/// <summary>Read some of a thing.</summary>
	/// <param name="from">Where to begin.</param>
	/// <param name="most">How much to read, if there is that much.</param>
	/// <returns>What there is, which is nothing if there is no such thing.</returns>
	byte[] Read(string name, long from = 0, int most = int.MaxValue);

	/// <summary>Keep something, in place of what has that name already. If that is cut short, what was there is there still.</summary>
	void Write(string name, ReadOnlySpan<byte> what);

	/// <summary>Begin something that grows. Until that is let go of, nobody can delete it.</summary>
	IGrowing Begin(string name);

	/// <summary>Let go of something for good.</summary>
	/// <returns>Whether it is gone, which it isn't while it grows, in this copy of the game or in another that is open.</returns>
	bool Delete(string name);
}
