using System.Security.Cryptography;
using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>
/// The keys of one game. There can be several of a kind, so that a new one can go out with the next version of a game while the
/// old one still works for everybody who hasn't got that yet.
/// </summary>
public sealed class KeyRing
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private Ring _ring;

	public KeyRing(string path)
	{
		_path = path;
		_ring = File.Exists(path) ? JsonSerializer.Deserialize<Ring>(File.ReadAllText(path), Json.Options)! : new Ring(0, []);
	}

	public IReadOnlyList<KeptKey> All()
	{
		lock (_lock)
			return _ring.Keys;
	}

	/// <summary>Make a key.</summary>
	/// <returns>What is kept of it, and the key itself, which nobody can be told again.</returns>
	public (KeptKey Kept, string Key) Make(KeyKind kind, string? note)
	{
		var key = Secret.Make(JsonNamingPolicy.CamelCase.ConvertName($"{kind}"));
		lock (_lock)
		{
			var kept = new KeptKey(_ring.Last + 1, kind, Convert.ToHexStringLower(Secret.HashOf(key)), DateTime.UtcNow, note);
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

	/// <summary>What whoever has the key with this hash may do.</summary>
	internal May MayOf(byte[] hash)
	{
		var may = May.Nothing;
		// All of them, whichever it is, so that how long it takes says nothing
		foreach (var key in All())
			if (CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(key.Hash)))
				may = key.Kind.May;
		return may;
	}

	private void Put(Ring ring)
	{
		Json.Write(_path, ring);
		_ring = ring;
	}

	private sealed record Ring(int Last, IReadOnlyList<KeptKey> Keys);
}
