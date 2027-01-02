using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>What was written for those who build a game, and who of them has read it. All else that is in the log is worked out from what is kept elsewhere.</summary>
/// <remarks>The groups ask it while nobody can change them, so it never asks them anything while nobody can change it: then each would wait for the other.</remarks>
public sealed class LogStore
{
	/// <summary>The most that programs can have written, so that one that goes astray doesn't bury the rest.</summary>
	public const int MostOfPrograms = 1000;

	/// <summary>The most that programs can have go for everybody at a time.</summary>
	public const int MostStanding = 30;

	private const int Most = 2 * MostOfPrograms;

	// Whoever wants to know how something came about looks at it a while later
	private static readonly TimeSpan Kept = TimeSpan.FromDays(90);

	private readonly string _path;
	private readonly Lock _lock = new();
	private Book _book;

	public LogStore(string path)
	{
		_path = path;
		_book = File.Exists(path) ? Json.Read<Book>(path) : new Book(0, [], []);
	}

	/// <summary>All that was written, oldest first.</summary>
	public IReadOnlyList<Entry> All()
	{
		lock (_lock)
			return _book.Entries;
	}

	/// <summary>All that was read, and by whom.</summary>
	public IReadOnlyList<Glance> Glances()
	{
		lock (_lock)
			return _book.Glances;
	}

	public Entry? Find(int id) => All().FirstOrDefault(entry => entry.Id == id);

	/// <summary>That only fixes are given out for now, if that is so.</summary>
	public Entry? OnlyFixes => All().LastOrDefault(static entry => entry is { Is: Entry.Sort.OnlyFixes, Over: null });

	/// <summary>Write something down.</summary>
	/// <param name="make">It, for the number that it gets.</param>
	/// <param name="over">The numbers of what has done all that it was for, so that it can go if there is no room.</param>
	/// <param name="read">The pieces of work whose builder wrote it, and so knows it already.</param>
	/// <returns>It, or null if there is no room.</returns>
	internal Entry? Write(Func<int, Entry> make, IReadOnlySet<int> over, IReadOnlyList<string> read)
	{
		lock (_lock)
		{
			var entry = make(_book.Last + 1);
			// Two may say so at the same moment, and it is over for both once one of them says that
			if (entry.Is is Entry.Sort.OnlyFixes && OnlyFixes is { } there)
				return there;
			var isProgram = entry.By is null && !entry.IsOwners;
			if (isProgram && entry.IsStanding && _book.Entries.Count(static one => one is { By: null, IsOwners: false, IsStanding: true }) >= MostStanding)
				return null;
			var since = entry.When - Kept;
			var entries = _book.Entries.Where(one => one.When > since || one.IsStanding || !over.Contains(one.Id)).ToList();
			if (!HasRoom() && entries.FindIndex(one => IsCounted(one) && over.Contains(one.Id)) is var old and >= 0)
				entries.RemoveAt(old);
			if (!HasRoom())
				return null;
			entries.Add(entry);
			Put(new Book(entry.Id, entries, [.. _book.Glances, .. read.Select(piece => new Glance($"{entry.Id}", piece, entry.When, entry.By ?? entry.As))]));
			return entry;

			bool HasRoom() => entries.Count(IsCounted) < (isProgram ? MostOfPrograms : Most);
			bool IsCounted(Entry one) => !isProgram || one is { By: null, IsOwners: false };
		}
	}

	/// <summary>Say that something doesn't go any more.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	internal Entry? End(int id, Closing over)
	{
		lock (_lock)
		{
			if (Find(id) is not { } entry)
				return null;
			if (entry.Over is not null)
				return entry;
			var now = entry with { Over = over };
			Put(_book with { Entries = [.. _book.Entries.Select(one => one.Id == id ? now : one)] });
			return now;
		}
	}

	/// <summary>Say that whoever builds a piece has looked, and what they have read.</summary>
	/// <param name="there">The names of all the pieces that there still are. What was read for any other is forgotten.</param>
	internal void Read(string piece, string? by, IReadOnlyList<string> ids, IReadOnlySet<string> there)
	{
		lock (_lock)
		{
			var now = DateTime.UtcNow;
			Put(_book with { Glances = [.. _book.Glances.Where(one => there.Contains(one.Piece) && !(one.Piece == piece && one.Id.Length == 0)), .. ids.Append("").Select(id => new Glance(id, piece, now, by))] });
		}
	}

	private void Put(Book book)
	{
		Json.Write(_path, book);
		_book = book;
	}

	private sealed record Book(int Last, IReadOnlyList<Entry> Entries, IReadOnlyList<Glance> Glances);
}
