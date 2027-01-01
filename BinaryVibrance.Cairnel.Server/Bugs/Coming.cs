namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Room for something that is on its way, and a folder for its files. Whatever isn't kept by the end goes again.</summary>
public sealed class Coming : IDisposable
{
	private readonly Action _over;

	/// <summary>Where the files go, called 1, 2 and so on.</summary>
	public string Folder { get; }

	/// <param name="over">Gives the room back.</param>
	internal Coming(string folder, Action over) => (Folder, _over) = (folder, over);

	public void Dispose()
	{
		_over();
		if (Directory.Exists(Folder))
			Directory.Delete(Folder, recursive: true);
	}
}
