namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Everybody who may sign in. Nobody is in here whom somebody else didn't put here.</summary>
public sealed class PeopleStore
{
	private readonly string _path;
	private readonly Lock _lock = new();
	private Book _book;

	public PeopleStore(string path)
	{
		_path = path;
		_book = File.Exists(path) ? Json.Read<Book>(path) : new Book(0, []);
	}

	public IReadOnlyList<Person> All()
	{
		lock (_lock)
			return [.. _book.People.OrderBy(static person => person.Name, StringComparer.OrdinalIgnoreCase)];
	}

	public Person? Find(long id)
	{
		lock (_lock)
			return _book.People.FirstOrDefault(person => person.Id == id);
	}

	/// <summary>Somebody as they are now, or null if they have been removed, even if they were invited again since.</summary>
	public Person? Again(Person person) => Find(person.Id) is { } now && now.Invitation == person.Invitation ? now : null;

	/// <summary>Let somebody sign in from now on. Who could already still can, with what they were allowed.</summary>
	public Person Invite(Account account)
	{
		lock (_lock)
			return Find(account.Id) ?? Put(new Person(account.Id, account.Name, _book.Last + 1));
	}

	/// <summary>Say what somebody may do with the server itself.</summary>
	/// <returns>Whether there is such a person.</returns>
	public bool Allow(long id, bool isOwner, bool addsGames)
	{
		lock (_lock)
		{
			if (Find(id) is not { } person)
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
			return Find(account.Id) is { } person ? Put(person with { Name = account.Name, LastIn = DateTime.UtcNow }) : null;
	}

	/// <summary>Have somebody be let in no longer, wherever they are signed in.</summary>
	/// <returns>Whether there was such a person.</returns>
	public bool Remove(long id)
	{
		lock (_lock)
		{
			if (Find(id) is null)
				return false;
			Write(_book with { People = [.. _book.People.Where(person => person.Id != id)] });
			return true;
		}
	}

	private Person Put(Person person)
	{
		Write(new Book(Math.Max(_book.Last, person.Invitation), [.. _book.People.Where(other => other.Id != person.Id), person]));
		return person;
	}

	// The disk first, so that nothing looks done that a restart would undo
	private void Write(Book book)
	{
		Json.Write(_path, book);
		_book = book;
	}

	private sealed record Book(int Last, IReadOnlyList<Person> People);
}
