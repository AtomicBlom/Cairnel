using System.Security.Cryptography;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>
/// The keys of one game. There can be several of a kind, so that a new one can go out with the next version of a game while the
/// old one still works for everybody who hasn't got that yet.
/// </summary>
public sealed class KeyRing
{
	/// <summary>The most that there can be. Each that somebody comes with is held against all of them.</summary>
	public const int Most = 100;

	private readonly string _path;
	private readonly Lock _lock = new();
	private Ring _ring;

	public KeyRing(string path)
	{
		_path = path;
		_ring = File.Exists(path) ? Json.Read<Ring>(path) : new Ring(0, []);
	}

	public IReadOnlyList<KeptKey> All()
	{
		lock (_lock)
			return _ring.Keys;
	}

	/// <summary>Make a key, of a kind or with scopes of its own.</summary>
	/// <param name="by">Who wants it, by their number, or null if it is the owner's key that does.</param>
	/// <returns>What is kept of it, and the key itself, which nobody can be told again. Null if there are too many already.</returns>
	internal (KeptKey Kept, string Key)? Make(KeyKind? kind, IReadOnlyList<Scope>? scopes, string? note, long? by)
	{
		var key = Secret.Make(kind is { } one ? JsonNamingPolicy.CamelCase.ConvertName($"{one}") : "key");
		lock (_lock)
		{
			if (_ring.Keys.Count >= Most)
				return null;
			var kept = new KeptKey(_ring.Last + 1, Convert.ToHexStringLower(Secret.HashOf(key)), DateTime.UtcNow, kind, note, by, scopes);
			Put(new Ring(kept.Id, [.. _ring.Keys, kept]));
			return (kept, key);
		}
	}

	/// <summary>Have a key open nothing any more.</summary>
	/// <returns>Whether there was one.</returns>
	public bool Delete(int id)
	{
		lock (_lock)
		{
			if (_ring.Keys.All(key => key.Id != id))
				return false;
			Put(_ring with { Keys = [.. _ring.Keys.Where(key => key.Id != id)] });
			return true;
		}
	}

	/// <summary>
	/// Have the keys that somebody made open nothing any more, as they know them. One that only sends may be out in a game, and whoever plays that
	/// knows it as well.
	/// </summary>
	public void DeleteThoseOf(long person)
	{
		lock (_lock)
			if (_ring.Keys.Any(IsTheirs))
				Put(_ring with { Keys = [.. _ring.Keys.Where(key => !IsTheirs(key))] });

		bool IsTheirs(KeptKey key) => key.By == person && !key.All.Contains(Scope.Send);
	}

	/// <summary>The key with this hash, or null if there is none.</summary>
	internal KeptKey? Find(byte[] hash)
	{
		KeptKey? found = null;
		// All of them, whichever it is, so that how long it takes says nothing
		foreach (var key in All())
			if (CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(key.Hash)))
				found = key;
		return found;
	}

	private void Put(Ring ring)
	{
		Json.Write(_path, ring);
		_ring = ring;
	}

	private sealed record Ring(int Last, IReadOnlyList<KeptKey> Keys);
}
