namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>The people of one game, and what each has to do with it.</summary>
public sealed class Crew
{
	private readonly string _path;
	private readonly PeopleStore _people;
	private readonly Lock _lock = new();
	private Book _book;

	public Crew(string path, PeopleStore people)
	{
		(_path, _people) = (path, people);
		_book = File.Exists(path) ? Json.Read<Book>(path) : new Book([]);
	}

	/// <summary>Everybody who has something to do with the game, and may still sign in.</summary>
	public IReadOnlyList<(Person Person, Role Role)> All()
	{
		lock (_lock)
			return [.. _book.People.Select(member => (Person: _people.Find(member.Id), member)).Where(static one => one.Person?.Invitation == one.member.Invitation).Select(static one => (one.Person!, one.member.Role))];
	}

	/// <summary>What somebody has to do with the game, or null if that is nothing. One that nobody runs is run by whoever has the server.</summary>
	public Role? RoleOf(Person person)
	{
		var all = All();
		return all.FirstOrDefault(one => one.Person.Id == person.Id && one.Person.Invitation == person.Invitation) is { Person: not null, Role: var role } ? role
			: person.IsOwner && all.All(static one => one.Role != Role.Run) ? Role.Run : null;
	}

	public void Put(Person person, Role role)
	{
		lock (_lock)
			Write([.. _book.People.Where(member => member.Id != person.Id), new Member(person.Id, role, person.Invitation)]);
	}

	/// <summary>Have somebody have nothing to do with the game any more.</summary>
	/// <returns>Whether they had.</returns>
	public bool Remove(long id)
	{
		lock (_lock)
		{
			if (_book.People.All(member => member.Id != id))
				return false;
			Write([.. _book.People.Where(member => member.Id != id)]);
			return true;
		}
	}

	// The disk first, so that nothing looks done that a restart would undo
	private void Write(IReadOnlyList<Member> people)
	{
		var book = new Book(people);
		Json.Write(_path, book);
		_book = book;
	}

	/// <param name="Id">A person's number.</param>
	/// <param name="Invitation">The invitation that they had. With a later one they begin anew.</param>
	private sealed record Member(long Id, Role Role, int Invitation);

	private sealed record Book(IReadOnlyList<Member> People);
}
