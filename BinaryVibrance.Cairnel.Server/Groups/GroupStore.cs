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
	private readonly BugStore _bugs;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<string, Held> _groups = new(StringComparer.Ordinal);
	private int _last;

	private string Count => Path.Combine(_folder, "count.txt");

	private long Length => _groups.Values.Sum(static held => held.Length);

	/// <param name="bugs">The bug reports that they are of.</param>
	/// <param name="old">A file that all of them may still be in together, which is read and then gone.</param>
	public GroupStore(string folder, BugStore bugs, string? old = null)
	{
		(_folder, _bugs) = (folder, bugs);
		Directory.CreateDirectory(folder);
		foreach (var file in new DirectoryInfo(folder).EnumerateFiles(Said, SearchOption.AllDirectories))
		{
			var group = Json.Read<SharedGroup>(file.FullName);
			_groups[group.Name] = new Held(group, file.Length);
		}
		var counted = File.Exists(Count) && int.TryParse(File.ReadAllText(Count), CultureInfo.InvariantCulture, out var last) ? last : 0;
		_last = _groups.Values.Select(static held => held.Group).SelectMany(static group => (group.Talk?.Suggestions ?? []).Select(static one => one.Version).Append(group.Version)).Append(counted).Max();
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
	/// <param name="read">The last message that it has read, if this is what there was to do about that.</param>
	public Writing Put(string name, int was, string text, string? by = null, Guid? read = null)
	{
		lock (_lock)
		{
			ForgetOld();
			var there = Find(name);
			if (was != (there?.Version ?? 0) && !(was == 0 && there is { Closed: not null }))
				return new Writing(null, Hindrance.Outdated);
			if (!MakeWay(text.Length, except: name))
				return new Writing(null, Hindrance.NoRoom);
			return new Writing(Write((there ?? new SharedGroup(name, 0, text)).Rewrite(Next(), text, by).DealtWithUntil(read)));
		}
	}

	/// <summary>Say that a group is done with. It goes by itself after <see cref="BugStore.KeptOnceClosed"/>.</summary>
	/// <param name="by">Who says so, or null if it is a program.</param>
	/// <param name="read">The last message that it has read, if this is what there was to do about that.</param>
	public Writing Close(string name, int was, string? by, string why, Guid? read = null)
	{
		lock (_lock)
		{
			if (Find(name) is { Closed: not null })
				return new Writing(null, Hindrance.Outdated);
			var ending = Ending(name, was, by, read);
			return ending.Group is { } group ? new Writing(Write(group.Close(Next(), by, why))) : ending;
		}
	}

	/// <summary>Take a group away, with all that was said about it.</summary>
	/// <param name="by">Who does, or null if it is a program.</param>
	/// <param name="read">The last message that it has read, if this is what there was to do about that.</param>
	/// <returns>Why it couldn't be, if it couldn't.</returns>
	public Hindrance Delete(string name, int was, string? by, Guid? read = null)
	{
		lock (_lock)
		{
			var ending = Ending(name, was, by, read);
			if (ending.Group is not null)
				Delete(name);
			return ending.Hindrance;
		}
	}

	/// <inheritdoc/>
	public SharedGroup? Change(string name, Func<SharedGroup, SharedGroup?> change)
	{
		lock (_lock)
			return Find(name) is { } group && change(group) is { } changed ? ReferenceEquals(group, changed) ? group : Write(changed) : null;
	}

	/// <inheritdoc/>
	/// <remarks>
	/// What is decided about a group goes for the bug reports in it. So no key decides while one of them is a stranger's that nobody has confirmed, as it
	/// couldn't about that one by itself.
	/// </remarks>
	public bool NeedsSomebody(SharedGroup topic, string? by) => by is null && Unconfirmed(topic.Numbers) is not null;

	/// <summary>One of some bug reports that a stranger sent and nobody has confirmed, if there is one.</summary>
	internal int? Unconfirmed(IEnumerable<int> numbers) => numbers.Select(_bugs.Find).FirstOrDefault(static bug => bug is { IsVouchedFor: false, Closed: null })?.Number;

	/// <inheritdoc/>
	/// <remarks>Another group can come to have the name of one that is gone, so no two suggestions of any have the same.</remarks>
	public int NextVersion(int was)
	{
		lock (_lock)
			return Next();
	}

	/// <inheritdoc/>
	public SharedGroup? TakeBack(SharedGroup topic, string id, string from) => topic.Closed is null && topic.Talk?.TakeBack(id, from) is { } talk ? topic.With(talk) : null;

	/// <inheritdoc/>
	public bool MakeRoom(long length)
	{
		lock (_lock)
			return MakeWay(length);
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

	// It as whoever wants it gone has to know it. What somebody has said and no program has read isn't for a program to throw away
	private Writing Ending(string name, int was, string? by, Guid? read)
	{
		if (Find(name) is not { } group || group.Version != was)
			return new Writing(null, Hindrance.Outdated);
		var heard = group.DealtWithUntil(read);
		return by is null && group.Closed is null && heard.Talk is { IsHeard: false } ? new Writing(null, Hindrance.Unheard) : new Writing(heard);
	}

	// Nothing goes unless that is enough, and never the one that it is for
	private bool MakeWay(long length, string? except = null)
	{
		var closed = InTurn().FindAll(held => held.Group.Name != except);
		if (Length + length - closed.Sum(static held => held.Length) > MostOfAll)
			return false;
		foreach (var held in closed.TakeWhile(_ => Length + length > MostOfAll))
			Delete(held.Group.Name);
		return true;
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
		Json.Write(Count, last);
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
