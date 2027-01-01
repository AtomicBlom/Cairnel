namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>What versions are made of, each file under the hash of what is in it, so that versions share what they have in common.</summary>
public sealed class FileStore
{
	/// <summary>The most that one may come to.</summary>
	public const long MostOfOne = 64 << 20;

	private readonly string _folder;
	private readonly Func<long> _most;

	public FileStore(string folder, Func<long> most)
	{
		(_folder, _most) = (folder, most);
		Directory.CreateDirectory(folder);
		foreach (var cut in Directory.EnumerateFiles(folder, "*.part").ToList())
			File.Delete(cut);
	}

	public bool Has(string hash) => Names.IsHash(hash) && File.Exists(PathOf(hash));

	public Stream? Open(string hash) => Has(hash) ? new FileStream(PathOf(hash), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete) : null;

	public bool HasRoomFor(long length) => new DirectoryInfo(_folder).EnumerateFiles().Sum(static file => file.Length) + length <= _most();

	/// <summary>Keep a file.</summary>
	/// <param name="isStill">Whether its sender may still have it kept, asked once it is all there.</param>
	/// <returns>Whether it is what its sender says, or null if they mayn't any more.</returns>
	public async Task<bool?> Keep(string hash, Stream sent, Func<bool> isStill, CancellationToken cancelled)
	{
		var part = Path.Combine(_folder, $"{Guid.NewGuid():N}.part");
		try
		{
			if (await Incoming.Write(sent, part, MostOfOne, cancelled) is not var (found, _) || found != hash)
				return false;
			if (!isStill())
				return null;
			File.Move(part, PathOf(hash), overwrite: true);
			return true;
		}
		finally
		{
			File.Delete(part);
		}
	}

	/// <summary>Let go of what no version uses any more, unless it is so new that its version may still be on the way.</summary>
	public void Tidy(IReadOnlySet<string> used)
	{
		foreach (var file in new DirectoryInfo(_folder).EnumerateFiles())
			if (Names.IsHash(file.Name) && !used.Contains(file.Name) && file.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-1))
				file.Delete();
	}

	// The hash was worked out here, so it is a name like any other that the server makes up
	private string PathOf(string hash) => Path.Combine(_folder, hash);
}
