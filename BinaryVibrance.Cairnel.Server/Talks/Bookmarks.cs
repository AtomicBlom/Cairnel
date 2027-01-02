namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>How far everybody has read what is said about each bug report, so that it is the same on all of their computers.</summary>
public sealed class Bookmarks
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private Dictionary<long, Dictionary<int, DateTime>> _read;

	public Bookmarks(string path)
	{
		_path = path;
		_read = File.Exists(path) ? Json.Read<Dictionary<long, Dictionary<int, DateTime>>>(path) : [];
	}

	/// <param name="person">Somebody's number.</param>
	/// <returns>The time of the last word that they have read, for each report that they have read anything of.</returns>
	public IReadOnlyDictionary<int, DateTime> Of(long person)
	{
		lock (_lock)
			return _read.GetValueOrDefault(person) ?? [];
	}

	/// <summary>Write down how far somebody has read. They never have read less than before.</summary>
	/// <param name="isThere">Whether there is still a report of a number, as the others are forgotten.</param>
	public void Put(long person, int number, DateTime until, Predicate<int> isThere)
	{
		lock (_lock)
		{
			var its = _read.GetValueOrDefault(person) ?? [];
			if (its.TryGetValue(number, out var was) && was >= until)
				return;
			var read = its.Where(one => one.Key != number && isThere(one.Key)).Append(new(number, until)).ToDictionary();
			// The disk first, so that nothing looks done that a restart would undo
			var all = new Dictionary<long, Dictionary<int, DateTime>>(_read) { [person] = read };
			Json.Write(_path, all);
			_read = all;
		}
	}
}
