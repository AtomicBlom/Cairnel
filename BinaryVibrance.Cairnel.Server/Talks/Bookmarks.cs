namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>How far everybody has read what is said about each thing of one sort, so that it is the same on all of their computers.</summary>
/// <typeparam name="TId">What each of those goes by.</typeparam>
public sealed class Bookmarks<TId> where TId : notnull
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private Dictionary<long, Dictionary<TId, DateTime>> _read;

	public Bookmarks(string path)
	{
		_path = path;
		_read = File.Exists(path) ? Json.Read<Dictionary<long, Dictionary<TId, DateTime>>>(path) : [];
	}

	/// <param name="person">Somebody's number.</param>
	/// <returns>The time of the last word that they have read, for each that they have read anything of.</returns>
	public IReadOnlyDictionary<TId, DateTime> Of(long person)
	{
		lock (_lock)
			return _read.GetValueOrDefault(person) ?? [];
	}

	/// <summary>Write down how far somebody has read. They never have read less than before.</summary>
	/// <param name="isThere">Whether there still is one that goes by that, as the others are forgotten.</param>
	public void Put(long person, TId topic, DateTime until, Predicate<TId> isThere)
	{
		lock (_lock)
		{
			var its = _read.GetValueOrDefault(person) ?? [];
			if (its.TryGetValue(topic, out var was) && was >= until)
				return;
			var read = its.Where(one => isThere(one.Key)).ToDictionary();
			read[topic] = until;
			// The disk first, so that nothing looks done that a restart would undo
			var all = new Dictionary<long, Dictionary<TId, DateTime>>(_read) { [person] = read };
			Json.Write(_path, all);
			_read = all;
		}
	}
}
