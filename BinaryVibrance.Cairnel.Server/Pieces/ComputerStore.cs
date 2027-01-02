using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>What each computer says that it has, so that it gets only the work that it can do.</summary>
public sealed partial class ComputerStore
{
	private const int Most = 100;
	private const int MostThings = 50;
	private const int LongestThing = 60;

	private readonly string _path;
	private readonly Lock _lock = new();
	private IReadOnlyList<Computer> _computers;

	public ComputerStore(string path)
	{
		_path = path;
		_computers = File.Exists(path) ? Json.Read<IReadOnlyList<Computer>>(path) : [];
	}

	public IReadOnlyList<Computer> All()
	{
		lock (_lock)
			return _computers;
	}

	/// <summary>Have a computer have some things, and nothing else.</summary>
	/// <returns>It as it is now, or null if there are too many others.</returns>
	internal Computer? Put(string name, IEnumerable<string> has)
	{
		lock (_lock)
		{
			var others = _computers.Where(one => !IsCalled(one, name)).ToList();
			if (others.Count >= Most)
				return null;
			var computer = new Computer(name, [.. has.Select(static thing => thing.Trim().ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal)], DateTime.UtcNow);
			Write([.. others.Append(computer).OrderBy(static one => one.Name, StringComparer.OrdinalIgnoreCase)]);
			return computer;
		}
	}

	/// <summary>Forget a computer that nothing is built on any more.</summary>
	/// <returns>Whether there was one.</returns>
	internal bool Delete(string name)
	{
		lock (_lock)
		{
			if (!_computers.Any(one => IsCalled(one, name)))
				return false;
			Write([.. _computers.Where(one => !IsCalled(one, name))]);
			return true;
		}
	}

	internal static bool IsCalled(Computer computer, string? name) => computer.Name.Equals(name, StringComparison.OrdinalIgnoreCase);

	internal static bool IsName(string? name) => name is not null && Allowed().IsMatch(name);

	internal static bool AreThings(IReadOnlyList<string> has) => has.Count <= MostThings && has.All(static thing => !string.IsNullOrWhiteSpace(thing) && thing.Length <= LongestThing && !thing.Contains(',') && !thing.Any(char.IsControl));

	private void Write(IReadOnlyList<Computer> computers)
	{
		Json.Write(_path, computers);
		_computers = computers;
	}

	[GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,62}\z")]
	private static partial Regex Allowed();
}
