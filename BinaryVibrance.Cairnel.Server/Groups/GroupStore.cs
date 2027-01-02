using System.Globalization;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>
/// The groups of bug reports that whoever fixes them works from, on any computer, each in a folder of its own. A change says which version it was made to,
/// so that only one of two gets a group that they both want, and neither writes over the other.
/// </summary>
public sealed class GroupStore : ITopics<string, SharedGroup>
{
	/// <summary>The most that the text of one may come to, in bytes.</summary>
	public const int MostOfOne = 256 << 10;

	// What is written of them is held in memory, all of it
	private const long MostOfAll = 32 << 20;
	private const string Said = "group.json";

	private readonly string _folder;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<string, Held> _groups = new(StringComparer.Ordinal);
	private int _last;

	private string Count => Path.Combine(_folder, "count.txt");

	private long Length => _groups.Values.Sum(static held => held.Length);

	/// <param name="old">A file that all of them may still be in together, which is read and then gone.</param>
	public GroupStore(string folder, string? old = null)
	{
		_folder = folder;
		Directory.CreateDirectory(folder);
		foreach (var file in new DirectoryInfo(folder).EnumerateFiles(Said, SearchOption.AllDirectories))
		{
			var group = Json.Read<SharedGroup>(file.FullName);
			_groups[group.Name] = new Held(group, file.Length);
		}
		var counted = File.Exists(Count) && int.TryParse(File.ReadAllText(Count), CultureInfo.InvariantCulture, out var last) ? last : 0;
		_last = Math.Max(counted, _groups.Values.Select(static held => held.Group.Version).DefaultIfEmpty().Max());
		if (!File.Exists(old))
			return;
		var all = Json.Read<Together>(old);
		WriteCount(Math.Max(_last, all.Last));
		foreach (var group in all.Groups.Where(group => !_groups.ContainsKey(group.Name)))
			Write(group);
		File.Delete(old);
	}

	/// <summary>Every group there is, by name.</summary>
	/// <param name="isWithClosed">Whether those are among them that were closed a little while ago.</param>
	public IReadOnlyList<SharedGroup> All(bool isWithClosed = false)
	{
		lock (_lock)
		{
			ForgetOld();
			return [.. _groups.Values.Select(static held => held.Group).Where(group => isWithClosed || group.Closed is null)];
		}
	}

	/// <inheritdoc/>
	public SharedGroup? Find(string name)
	{
		lock (_lock)
			return _groups.GetValueOrDefault(name)?.Group;
	}

	/// <summary>Write a group. One that is closed can be begun again, and then has all that was said about it.</summary>
	/// <param name="was">The version that was changed, or 0 if it is a new one.</param>
	/// <param name="by">Who writes it, or null if it is a program.</param>
	/// <param name="isHeard">Whether that is what there was to do about what somebody said.</param>
	/// <returns>It as it is now, or null if somebody else changed it first.</returns>
	public SharedGroup? Put(string name, int was, string text, string? by = null, bool isHeard = false)
	{
		lock (_lock)
		{
			ForgetOld();
			var there = Find(name);
			if (was != (there?.Version ?? 0) && !(was == 0 && there is { Closed: not null }))
				return null;
			var group = (there ?? new SharedGroup(name, 0, text)).Rewrite(Next(), text, by);
			return Write(isHeard ? group.DealtWith(by) : group);
		}
	}

	/// <summary>Say that a group is done with. It goes by itself after <see cref="BugStore.KeptOnceClosed"/>.</summary>
	/// <returns>It as it is now, or null if it wasn't at that version any more.</returns>
	public SharedGroup? Close(string name, int was, string? by, string why)
	{
		lock (_lock)
			return Find(name) is { Closed: null } group && group.Version == was ? Write(group.Close(Next(), by, why)) : null;
	}

	/// <summary>Take a group away.</summary>
	/// <returns>Whether it was still at that version.</returns>
	public bool Delete(string name, int was)
	{
		lock (_lock)
		{
			if (Find(name) is not { } group || group.Version != was)
				return false;
			Delete(name);
			return true;
		}
	}

	/// <inheritdoc/>
	public SharedGroup? Change(string name, Func<SharedGroup, SharedGroup?> change)
	{
		lock (_lock)
			return Find(name) is { } group && change(group) is { } changed ? ReferenceEquals(group, changed) ? group : Write(changed) : null;
	}

	/// <inheritdoc/>
	public SharedGroup? TakeBack(SharedGroup topic, string id, string from) => topic.Talk?.TakeBack(id, from) is { } talk ? topic.With(talk) : null;

	/// <inheritdoc/>
	public bool MakeRoom(long length)
	{
		lock (_lock)
		{
			var closed = InTurn();
			if (Length + length - closed.Sum(held => held.Length) > MostOfAll)
				return false;
			foreach (var held in closed.TakeWhile(_ => Length + length > MostOfAll))
				Delete(held.Group.Name);
			return true;
		}
	}

	/// <inheritdoc/>
	public void Keep(string name, string what, JsonElement? contents)
	{
		lock (_lock)
		{
			if (!_groups.ContainsKey(name))
				return;
			if (contents is { } there)
				Json.Write(SealedPathOf(name, what), there);
			else
				File.Delete(SealedPathOf(name, what));
		}
	}

	/// <inheritdoc/>
	public JsonElement? Open(string name, string what)
	{
		lock (_lock)
			return _groups.ContainsKey(name) && File.Exists(SealedPathOf(name, what)) ? Json.Read<JsonElement>(SealedPathOf(name, what)) : null;
	}

	private void ForgetOld()
	{
		var since = DateTime.UtcNow - BugStore.KeptOnceClosed;
		foreach (var held in InTurn().TakeWhile(held => held.Group.Closed!.When < since))
			Delete(held.Group.Name);
	}

	// Those that are done with, as they are to go
	private List<Held> InTurn() => [.. _groups.Values.Where(static held => held.Group.Closed is not null).OrderBy(static held => held.Group.Closed!.When)];

	// Written down before it is used, so that it is never given out again whatever happens next
	private int Next()
	{
		WriteCount(_last + 1);
		return _last;
	}

	private void WriteCount(int last)
	{
		File.WriteAllText(Count, last.ToString(CultureInfo.InvariantCulture));
		_last = last;
	}

	// The disk first, so that nothing looks done that a restart would undo
	private SharedGroup Write(SharedGroup group)
	{
		Directory.CreateDirectory(PathOf(group.Name));
		_groups[group.Name] = new Held(group, Json.Write(Path.Combine(PathOf(group.Name), Said), group));
		return group;
	}

	private void Delete(string name)
	{
		Directory.Delete(PathOf(name), recursive: true);
		_groups.Remove(name);
	}

	// Some names, such as con, are no folder's in Windows
	private string PathOf(string name) => Path.Combine(_folder, $"of-{name}");

	private string SealedPathOf(string name, string what) => Path.Combine(PathOf(name), $"{what}.json");

	/// <param name="Said">How many bytes there are of what is written of it.</param>
	private sealed record Held(SharedGroup Group, long Said)
	{
		public long Length => Said + (Group.Talk?.Sealed ?? 0);
	}

	private sealed record Together(int Last, IReadOnlyList<SharedGroup> Groups);
}
