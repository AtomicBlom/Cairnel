namespace BinaryVibrance.Cairnel.Client.Storage;

/// <summary>Keeps things for as long as the game is open, for tests and for a game that has nowhere to keep anything.</summary>
public sealed class MemoryStorage : IStorage
{
	private readonly Lock _lock = new();
	private readonly Dictionary<string, MemoryStream> _things = [];
	private readonly HashSet<string> _growing = [];

	public IReadOnlyList<string> All()
	{
		lock (_lock)
			return [.. _things.Keys];
	}

	public byte[] Read(string name, long from = 0, int most = int.MaxValue)
	{
		lock (_lock)
			return _things.TryGetValue(name, out var thing) && from < thing.Length ? thing.GetBuffer().AsSpan((int)from, (int)Math.Min(most, thing.Length - from)).ToArray() : [];
	}

	public void Write(string name, ReadOnlySpan<byte> what)
	{
		var thing = new MemoryStream();
		thing.Write(what);
		lock (_lock)
			_things[name] = thing;
	}

	public IGrowing Begin(string name)
	{
		Write(name, []);
		lock (_lock)
			_growing.Add(name);
		return new Growing(this, name);
	}

	public bool Delete(string name)
	{
		lock (_lock)
		{
			if (_growing.Contains(name))
				return false;
			_things.Remove(name);
			return true;
		}
	}

	private sealed class Growing(MemoryStorage storage, string name) : IGrowing
	{
		public void Add(ReadOnlySpan<byte> more)
		{
			lock (storage._lock)
				storage._things[name].Write(more);
		}

		public void Dispose()
		{
			lock (storage._lock)
				storage._growing.Remove(name);
		}
	}
}
