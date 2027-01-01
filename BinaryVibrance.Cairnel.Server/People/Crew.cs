namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>The people of one game, and what each has to do with it.</summary>
public sealed class Crew
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private readonly Dictionary<long, Role> _roles = [];

	public Crew(string path)
	{
		_path = path;
		if (!File.Exists(path))
			return;
		foreach (var (id, role) in Json.Read<Book>(path).People)
			_roles[id] = role;
	}

	public IReadOnlyList<Member> All()
	{
		lock (_lock)
			return [.. _roles.Select(static pair => new Member(pair.Key, pair.Value))];
	}

	/// <summary>What somebody has to do with the game, or null if that is nothing. One that nobody runs is run by whoever has the server.</summary>
	public Role? RoleOf(Person person)
	{
		lock (_lock)
			return _roles.TryGetValue(person.Id, out var role) ? role : person.IsOwner && !_roles.ContainsValue(Role.Run) ? Role.Run : null;
	}

	public bool Has(long id)
	{
		lock (_lock)
			return _roles.ContainsKey(id);
	}

	public void Put(long id, Role role)
	{
		lock (_lock)
		{
			_roles[id] = role;
			Write();
		}
	}

	/// <summary>Have somebody have nothing to do with the game any more.</summary>
	/// <returns>Whether they had.</returns>
	public bool Remove(long id)
	{
		lock (_lock)
		{
			if (!_roles.Remove(id))
				return false;
			Write();
			return true;
		}
	}

	private void Write() => Json.Write(_path, new Book(All()));

	/// <param name="Id">A person's number.</param>
	public sealed record Member(long Id, Role Role);

	private sealed record Book(IReadOnlyList<Member> People);
}
