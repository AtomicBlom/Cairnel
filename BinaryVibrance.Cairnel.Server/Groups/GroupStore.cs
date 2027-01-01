namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>
/// The groups of bug reports that whoever fixes them works from, on any computer. A change says which version it was made to, so that only one of two
/// gets a group that they both want, and neither writes over the other.
/// </summary>
public sealed class GroupStore
{
	/// <summary>The most that the text of one may come to, in bytes.</summary>
	public const int MostOfOne = 256 << 10;

	// All of them are written each time that one is
	private const int MostOfAll = 16 << 20;

	private readonly string _path;
	private readonly Lock _lock = new();
	private Shelf _shelf;

	public GroupStore(string path)
	{
		_path = path;
		_shelf = File.Exists(path) ? Json.Read<Shelf>(path) : new Shelf(0, []);
	}

	public IReadOnlyList<SharedGroup> All()
	{
		lock (_lock)
			return _shelf.Groups;
	}

	public bool HasRoomFor(string text) => All().Sum(static group => (long)group.Text.Length) + text.Length <= MostOfAll;

	/// <summary>Write a group.</summary>
	/// <param name="was">The version that was changed, or 0 if it is a new one.</param>
	/// <returns>It as it is now, or null if somebody else changed it first.</returns>
	public SharedGroup? Put(string name, int was, string text)
	{
		lock (_lock)
		{
			if (VersionOf(name) != was)
				return null;
			var group = new SharedGroup(name, _shelf.Last + 1, text);
			Write(new Shelf(group.Version, [.. Others(name).Append(group).OrderBy(static one => one.Name, StringComparer.Ordinal)]));
			return group;
		}
	}

	/// <summary>Take a group away.</summary>
	/// <returns>Whether it was still at that version.</returns>
	public bool Delete(string name, int was)
	{
		lock (_lock)
		{
			if (was == 0 || VersionOf(name) != was)
				return false;
			Write(_shelf with { Groups = [.. Others(name)] });
			return true;
		}
	}

	private int VersionOf(string name) => _shelf.Groups.FirstOrDefault(group => group.Name == name)?.Version ?? 0;

	private IEnumerable<SharedGroup> Others(string name) => _shelf.Groups.Where(group => group.Name != name);

	// The disk first, so that nothing looks done that a restart would undo
	private void Write(Shelf shelf)
	{
		Json.Write(_path, shelf);
		_shelf = shelf;
	}

	private sealed record Shelf(int Last, IReadOnlyList<SharedGroup> Groups);
}
