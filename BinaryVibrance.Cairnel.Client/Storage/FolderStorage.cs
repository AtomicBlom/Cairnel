namespace BinaryVibrance.Cairnel.Client.Storage;

/// <summary>A folder on the disk. Several copies of a game can be open and share one.</summary>
public sealed class FolderStorage : IStorage
{
	private const string Half = ".new";

	private readonly string _folder;

	/// <param name="folder">Where it is. It needn't be there yet, and has nothing else in it.</param>
	public FolderStorage(string folder) => _folder = folder;

	public IReadOnlyList<string> All() => Directory.Exists(_folder) ? [.. Directory.EnumerateFiles(_folder).Select(static path => Path.GetFileName(path)).Where(static name => !name.EndsWith(Half, StringComparison.Ordinal))] : [];

	public byte[] Read(string name, long from = 0, int most = int.MaxValue)
	{
		try
		{
			using var file = new FileStream(PathOf(name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			var read = new byte[Math.Clamp(file.Length - from, 0, most)];
			file.Position = Math.Min(from, file.Length);
			return read.AsSpan(0, file.ReadAtLeast(read, read.Length, throwOnEndOfStream: false)).ToArray();
		}
		catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
		{
			return [];
		}
	}

	public void Write(string name, ReadOnlySpan<byte> what)
	{
		Directory.CreateDirectory(_folder);
		var beside = PathOf($"{name}-{Id.New()}{Half}");
		try
		{
			File.WriteAllBytes(beside, what);
			File.Move(beside, PathOf(name), overwrite: true);
		}
		catch
		{
			File.Delete(beside);
			throw;
		}
	}

	public IGrowing Begin(string name)
	{
		Directory.CreateDirectory(_folder);
		return new Growing(new FileStream(PathOf(name), FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0));
	}

	public bool Delete(string name)
	{
		try
		{
			// Linux would delete a file that somebody is writing, so nobody else may have it open
			using var file = new FileStream(PathOf(name), FileMode.Open, FileAccess.ReadWrite, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
			return true;
		}
		catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
		{
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}

	private string PathOf(string name) => Path.Combine(_folder, name);

	private sealed class Growing(FileStream file) : IGrowing
	{
		public void Add(ReadOnlySpan<byte> more) => file.Write(more);

		public void Dispose() => file.Dispose();
	}
}
