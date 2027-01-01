namespace BinaryVibrance.Cairnel.Client.Storage;

/// <summary>Something that more is added to. Disposing of it says that it is whole.</summary>
public interface IGrowing : IDisposable
{
	/// <summary>Add to the end of it. Once this is over, it is there even if the game crashes.</summary>
	void Add(ReadOnlySpan<byte> more);
}
