namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>Files of the game's own that came with sessions, such as replays. Nothing here looks inside them.</summary>
public sealed class RecordingStore
{
	/// <summary>The most that one may come to.</summary>
	public const long MostOfOne = 32 << 20;

	private readonly string _folder;
	private readonly Func<long> _most;

	public RecordingStore(string folder, Func<long> most)
	{
		(_folder, _most) = (folder, most);
		Directory.CreateDirectory(folder);
		foreach (var cut in Directory.EnumerateFiles(folder, "*.part").ToList())
			File.Delete(cut);
	}

	public bool HasRoomFor(long length) => new DirectoryInfo(_folder).EnumerateFiles().Sum(static file => file.Length) + length <= _most();

	public Stream? Open(int session, string hash) =>
		Incoming.IsHash(hash) && File.Exists(PathOf(session, hash)) ? new FileStream(PathOf(session, hash), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete) : null;

	/// <summary>Keep a file under the hash of what is in it, if that is what its sender says it is.</summary>
	public async Task<Taken> Keep(int session, string hash, Stream sent, CancellationToken cancelled)
	{
		var part = Path.Combine(_folder, $"{Guid.NewGuid():N}.part");
		try
		{
			if (await Incoming.Write(sent, part, MostOfOne, cancelled) is not var (found, _))
				return Taken.TooLong;
			if (found != hash)
				return Taken.Unsound;
			File.Move(part, PathOf(session, hash), overwrite: true);
			return Taken.Kept;
		}
		finally
		{
			File.Delete(part);
		}
	}

	/// <summary>Let go of what came with a session.</summary>
	public void Forget(int session)
	{
		foreach (var path in Directory.EnumerateFiles(_folder, $"{session}-*").ToList())
			File.Delete(path);
	}

	private string PathOf(int session, string hash) => Path.Combine(_folder, $"{session}-{hash}");
}
