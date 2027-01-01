using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>
/// The groups of bug reports that whoever fixes them works from, on any computer. A change says which version it was made to, so that only one of two
/// gets a group that they both want, and neither writes over the other.
/// </summary>
public sealed class GroupStore
{
	/// <summary>The most that the text of one may come to, in bytes.</summary>
	public const int MostOfOne = 256 << 10;

	private readonly string _path;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<string, SharedGroup> _groups = new(StringComparer.Ordinal);
	private int _last;

	public GroupStore(string path)
	{
		_path = path;
		if (!File.Exists(path) || JsonSerializer.Deserialize<Shelf>(File.ReadAllText(path), Json.Options) is not { } shelf)
			return;
		_last = shelf.Last;
		foreach (var group in shelf.Groups)
			_groups[group.Name] = group;
	}

	public IReadOnlyList<SharedGroup> All()
	{
		lock (_lock)
			return [.. _groups.Values];
	}

	/// <summary>Write a group.</summary>
	/// <param name="was">The version that was changed, or 0 if it is a new one.</param>
	/// <returns>It as it is now, or null if somebody else changed it first.</returns>
	public SharedGroup? Put(string name, int was, string text)
	{
		lock (_lock)
		{
			if (VersionOf(name) != was)
				return null;
			var group = new SharedGroup(name, ++_last, text);
			_groups[name] = group;
			Write();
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
			_groups.Remove(name);
			Write();
			return true;
		}
	}

	private int VersionOf(string name) => _groups.TryGetValue(name, out var group) ? group.Version : 0;

	private void Write() => Json.Write(_path, new Shelf(_last, [.. _groups.Values]));

	private sealed record Shelf(int Last, IReadOnlyList<SharedGroup> Groups);
}
