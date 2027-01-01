using System.Diagnostics.CodeAnalysis;

namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Everybody who may sign in. Nobody is in here whom somebody else didn't put here.</summary>
public sealed class PeopleStore
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private readonly Dictionary<long, Person> _people = [];
	private int _last;

	public PeopleStore(string path)
	{
		_path = path;
		if (!File.Exists(path))
			return;
		var book = Json.Read<Book>(path);
		_last = book.Last;
		foreach (var person in book.People)
			_people[person.Id] = person;
	}

	public IReadOnlyList<Person> All()
	{
		lock (_lock)
			return [.. _people.Values.OrderBy(static person => person.Name, StringComparer.OrdinalIgnoreCase)];
	}

	public Person? Find(long id)
	{
		lock (_lock)
			return _people.GetValueOrDefault(id);
	}

	/// <summary>Let somebody sign in from now on. Who could already still can, with what they were allowed.</summary>
	public Person Invite(Account account)
	{
		lock (_lock)
			return _people.TryGetValue(account.Id, out var there) ? there : Put(new Person(account.Id, account.Name, ++_last));
	}

	/// <summary>Say what somebody may do with the server itself.</summary>
	/// <returns>Whether there is such a person.</returns>
	public bool Allow(long id, bool isOwner, bool addsGames)
	{
		lock (_lock)
		{
			if (!_people.TryGetValue(id, out var person))
				return false;
			Put(person with { IsOwner = isOwner, AddsGames = addsGames });
			return true;
		}
	}

	/// <summary>GitHub says that somebody is at the door.</summary>
	/// <returns>Who it is, or null if nobody invited them.</returns>
	public Person? Welcome(Account account)
	{
		lock (_lock)
			return _people.TryGetValue(account.Id, out var person) ? Put(person with { Name = account.Name, LastIn = DateTime.UtcNow }) : null;
	}

	/// <summary>Have somebody be let in no longer, wherever they are signed in.</summary>
	/// <returns>Whether there was such a person.</returns>
	public bool Remove(long id)
	{
		lock (_lock)
		{
			if (!_people.Remove(id))
				return false;
			Write();
			return true;
		}
	}

	private Person Put(Person person)
	{
		_people[person.Id] = person;
		Write();
		return person;
	}

	private void Write() => Json.Write(_path, new Book(_last, [.. _people.Values]));

	private sealed record Book(int Last, IReadOnlyList<Person> People);
}
