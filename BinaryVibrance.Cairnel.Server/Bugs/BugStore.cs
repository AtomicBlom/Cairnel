using System.Globalization;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>
/// The bug reports of a game, each in a folder under its number. Once there is no room it takes no more, rather than lose one that
/// nobody has dealt with.
/// </summary>
public sealed class BugStore : ITopics<int, KeptBug>
{
	/// <summary>The most that one may come to, files and all.</summary>
	public const long MostOfOne = 80 << 20;

	/// <summary>The most times that one can be tried.</summary>
	public const int MostEvidence = 20;

	/// <summary>The most that there can be that nobody vouches for.</summary>
	public const int MostOfStrangers = 1000;

	/// <summary>The most that there can be that programs found and that are neither confirmed nor closed, so that one that goes astray doesn't bury the rest.</summary>
	public const int MostOfPrograms = 200;

	/// <summary>The most that one file may come to of those that show what was found, as films of it can be of any length.</summary>
	public const long MostOfFinding = 20 << 20;

	/// <summary>The most times that somebody can say of one that it isn't right yet.</summary>
	public const int MostObjections = 50;

	/// <summary>How long one is still there after it was closed.</summary>
	public static readonly TimeSpan KeptOnceClosed = TimeSpan.FromDays(30);

	// Four digits from the start, as shorter numbers are easily taken for others
	private const int First = 1001;
	private const string Said = "bug.json";

	// What they say is held in memory, all of it, and their files aren't
	private const long MostSaidByStrangers = 32 << 20;

	private readonly string _folder;
	private readonly Func<long> _most;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<int, Held> _bugs = [];
	private long _coming;
	// How much of that programs found
	private long _comingFound;
	private int _last;

	private string Count => Path.Combine(_folder, "count.txt");

	// With what is on its way
	private long Length => _bugs.Values.Sum(static held => held.Length) + _coming;

	/// <param name="most">The most that all of them may come to.</param>
	public BugStore(string folder, Func<long> most)
	{
		(_folder, _most) = (folder, most);
		Directory.CreateDirectory(folder);
		foreach (var cut in Directory.EnumerateDirectories(folder, "*.part").ToList())
			Directory.Delete(cut, recursive: true);
		foreach (var file in new DirectoryInfo(folder).EnumerateFiles(Said, SearchOption.AllDirectories))
		{
			var bug = Json.Read<KeptBug>(file.FullName);
			_bugs[bug.Number] = Held.Of(bug, file.Length);
		}
		var counted = File.Exists(Count) && int.TryParse(File.ReadAllText(Count), CultureInfo.InvariantCulture, out var last) ? last : First - 1;
		_last = Math.Max(counted, _bugs.Keys.LastOrDefault());
	}

	/// <summary>Every bug report there is, oldest first, with those that were closed a little while ago.</summary>
	public IReadOnlyList<KeptBug> All()
	{
		lock (_lock)
		{
			ForgetOld();
			return [.. _bugs.Values.Select(static held => held.Bug)];
		}
	}

	public KeptBug? Find(int number)
	{
		lock (_lock)
			return _bugs.GetValueOrDefault(number)?.Bug;
	}

	/// <summary>A file that came with a bug report, or with what was found when it was tried.</summary>
	/// <param name="evidence">Which time that it was tried, counted from 1, or 0 for what came with the report itself.</param>
	/// <param name="file">Which file, counted from 1.</param>
	/// <returns>What it is and what is in it, or null if there is none.</returns>
	public (BugFile File, Stream Contents)? Open(KeptBug bug, int evidence, int file)
	{
		var files = evidence == 0 ? bug.Files : bug.Evidence?.ElementAtOrDefault(evidence - 1)?.Files;
		if (files?.ElementAtOrDefault(file - 1) is not { } there)
			return null;
		var folder = evidence == 0 ? PathOf(bug.Number) : EvidencePathOf(bug.Number, evidence);
		return (there, new FileStream(Path.Combine(folder, $"{file}"), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete));
	}

	/// <summary>
	/// Make room for a bug report, or for what was found when one was tried, before any of it is read. Those that are closed make way for it, unless it
	/// is from a stranger, or a program found it.
	/// </summary>
	/// <param name="length">How much there is of it.</param>
	/// <param name="isFromStranger">Whether anybody could have sent it.</param>
	/// <param name="isFound">Whether it is a bug report that a program found.</param>
	/// <returns>Where to put it, or null if there is no room.</returns>
	public Coming? Prepare(long length, bool isFromStranger, bool isFound = false)
	{
		var folder = Path.Combine(_folder, $"{Guid.NewGuid():N}.part");
		lock (_lock)
		{
			ForgetOld();
			if (isFromStranger || isFound)
			{
				if (Length + length > Room.ForStrangers(_most()))
					return null;
				var theirs = _bugs.Values.Where(held => !held.Bug.IsVouchedFor && held.Bug.IsFound == isFound).ToList();
				if (theirs.Sum(static held => held.Sent) >= MostSaidByStrangers)
					return null;
				if (isFound ? theirs.Sum(static held => held.Length) + _comingFound + length > Room.ForPrograms(_most()) : theirs.Count >= MostOfStrangers)
					return null;
			}
			else if (!MakeWay(length))
				return null;
			Directory.CreateDirectory(folder);
			_coming += length;
			_comingFound += isFound ? length : 0;
		}
		return new Coming(folder, () =>
		{
			lock (_lock)
			{
				_coming -= length;
				_comingFound -= isFound ? length : 0;
			}
		});
	}

	/// <summary>Keep a bug report. One that is there already, because its sender never heard that it had come, is only found again.</summary>
	/// <param name="sender">Which key it came with.</param>
	/// <param name="prepared">Where its files are.</param>
	/// <returns>It, and whether it is a new one. Null if a program found it, and there are as many of those waiting as there can be.</returns>
	public (KeptBug Kept, bool IsNew)? Keep(Bug bug, IReadOnlyList<BugFile> files, Sender sender, Coming prepared)
	{
		lock (_lock)
		{
			if (_bugs.Values.FirstOrDefault(held => held.Bug.Bug.Id == bug.Id) is { } there)
				return (there.Bug, false);
			if (sender.IsProgram && _bugs.Values.Count(static held => held.Bug is { IsFound: true, IsVouchedFor: false, Closed: null }) >= MostOfPrograms)
				return null;
			var kept = new KeptBug(NextNumber(), DateTime.UtcNow, bug, files, sender);
			var said = Json.Write(Path.Combine(prepared.Folder, Said), kept);
			Directory.Move(prepared.Folder, PathOf(kept.Number));
			_bugs.Add(kept.Number, Held.Of(kept, said));
			return (kept, true);
		}
	}

	/// <summary>A number that nothing has had yet, for a bug report or for whatever is counted along with them.</summary>
	internal int NextNumber()
	{
		lock (_lock)
		{
			// Written down before it is used, so that it is never given out again whatever happens next
			Json.Write(Count, _last + 1);
			return ++_last;
		}
	}

	/// <summary>One of some bug reports that a stranger sent and nobody has confirmed, if there is one.</summary>
	internal int? Unconfirmed(IEnumerable<int> numbers) => numbers.Select(Find).FirstOrDefault(static bug => bug is { IsVouchedFor: false, Closed: null })?.Number;

	/// <summary>Say that a bug report is to be dealt with, though nobody vouches for where it came from.</summary>
	/// <returns>Whether there is one of that number.</returns>
	public bool Confirm(int number, string? by)
	{
		lock (_lock)
		{
			if (Find(number) is not { } bug)
				return false;
			if (!bug.IsVouchedFor)
				Change(bug with { Confirmed = new Confirmation(DateTime.UtcNow, by) });
			return true;
		}
	}

	/// <summary>Write down what whoever sorts bug reports made of one.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	public KeptBug? Sort(int number, SortingChange change, string? by) => Change(number, bug => bug.DealtWith(by) with { Sorting = (bug.Sorting ?? Sorting.None).With(change, by) });

	/// <inheritdoc/>
	public KeptBug? Change(int number, Func<KeptBug, KeptBug?> change)
	{
		lock (_lock)
			return Find(number) is { } bug && change(bug) is { } changed ? ReferenceEquals(bug, changed) ? bug : Change(changed) : null;
	}

	/// <inheritdoc/>
	public void Keep(int number, string name, JsonElement? contents)
	{
		lock (_lock)
		{
			if (contents is { } there)
				Json.Write(SealedPathOf(number, name), there);
			else
				File.Delete(SealedPathOf(number, name));
		}
	}

	/// <inheritdoc/>
	public JsonElement? Open(int number, string name)
	{
		lock (_lock)
			return File.Exists(SealedPathOf(number, name)) ? Json.Read<JsonElement>(SealedPathOf(number, name)) : null;
	}

	/// <summary>The bug report that stands for one: the one that it is the same as, or else itself.</summary>
	public KeptBug? FirstOf(int number)
	{
		lock (_lock)
			return Find(number) is { } bug ? Find(bug.SameAs ?? number) : null;
	}

	/// <inheritdoc/>
	public bool NeedsSomebody(KeptBug topic, string? by) => topic.NeedsSomebody(by);

	/// <inheritdoc/>
	/// <remarks>No report ever has the number of another, so each can count for itself.</remarks>
	public int NextVersion(int was) => was + 1;

	/// <inheritdoc/>
	public bool Says(KeptBug topic, string words) => topic.Bug.Says(words);

	/// <inheritdoc/>
	public KeptBug? TakeBack(KeptBug topic, string id, string from)
	{
		lock (_lock)
			return topic.TakeBack(id, from, Following(topic.Number).Count > 0);
	}

	/// <summary>Whether a bug report stands for any that a player sent and nobody has confirmed, which would be dealt with along with it.</summary>
	internal bool IsFollowedByStrangers(int number)
	{
		lock (_lock)
			return Following(number).Exists(static bug => bug is { IsVouchedFor: false, IsFound: false });
	}

	/// <inheritdoc/>
	public bool MakeRoom(long length, bool isOwners)
	{
		lock (_lock)
			return MakeWay(length);
	}

	/// <summary>
	/// Say that a bug report is about the same thing as another, which stands for it from then on, so that it is dealt with once that one is. Those that
	/// it stood for itself go along.
	/// </summary>
	/// <param name="by">Who says so, or null if it is a program.</param>
	/// <returns>Every one that is different now, this one first, or none if there aren't two.</returns>
	public IReadOnlyList<KeptBug> Join(int number, int other, string? by)
	{
		lock (_lock)
		{
			if (Find(number) is not { } bug || FirstOf(other) is not { } first || first.Number == number)
				return [];
			return [.. Following(number).Prepend(bug.DealtWith(by)).Select(one => Change(one with { SameAs = first.Number }))];
		}
	}

	/// <summary>Say that a bug report isn't the same as another after all.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	public KeptBug? Part(int number)
	{
		lock (_lock)
			return Find(number) is { } bug ? Change(bug with { SameAs = null }) : null;
	}

	/// <summary>Keep what was found when a bug report was tried.</summary>
	/// <param name="prepared">Where its files are.</param>
	/// <returns>It as it is now, or null if it isn't there any more, or has been tried as often as it can be.</returns>
	public KeptBug? Keep(int number, string? by, Finding finding, IReadOnlyList<BugFile> files, Coming prepared)
	{
		lock (_lock)
		{
			if (Find(number) is not { } bug || bug.Evidence is { Count: >= MostEvidence })
				return null;
			var evidence = new Evidence(DateTime.UtcNow, finding, files, by);
			var folder = EvidencePathOf(number, (bug.Evidence?.Count ?? 0) + 1);
			// Left by a time when the server was stopped before it had written the rest
			if (Directory.Exists(folder))
				Directory.Delete(folder, recursive: true);
			Directory.Move(prepared.Folder, folder);
			return Change(bug.DealtWith(by) with { Evidence = [.. bug.Evidence ?? [], evidence] });
		}
	}

	/// <summary>Say that a bug report has been dealt with. It goes by itself after <see cref="KeptOnceClosed"/>.</summary>
	/// <returns>Whether there is one of that number.</returns>
	public bool Close(int number, string? by, string why)
	{
		lock (_lock)
		{
			if (Find(number) is not { } bug)
				return false;
			if (bug.Closed is null)
				Change(bug.DealtWith(by) with { Closed = new Closing(DateTime.UtcNow, by, why) });
			return true;
		}
	}

	/// <summary>
	/// Say that a bug report isn't right yet, whatever was done about it. It is open again after that, by itself if it was the same as another.
	/// </summary>
	/// <returns>It as it is now, or null if it isn't there any more, or that has been said as often as it can be.</returns>
	public KeptBug? Object(int number, string? by, string text)
	{
		lock (_lock)
			return Find(number) is { Objections: not { Count: >= MostObjections } } bug ? Change(bug with { Closed = null, SameAs = null, Objections = [.. bug.Objections ?? [], new Objection(DateTime.UtcNow, text, by)] }) : null;
	}

	/// <summary>Let go of a bug report that has been dealt with. Those that were the same as it are by themselves again.</summary>
	/// <returns>Whether there was one.</returns>
	public bool Delete(int number)
	{
		lock (_lock)
		{
			if (!_bugs.ContainsKey(number))
				return false;
			foreach (var same in Following(number))
				Change(same with { SameAs = null });
			Directory.Delete(PathOf(number), recursive: true);
			return _bugs.Remove(number);
		}
	}

	private void ForgetOld()
	{
		var since = DateTime.UtcNow - KeptOnceClosed;
		foreach (var (number, _, _) in InTurn().TakeWhile(closed => closed.When < since))
			Delete(number);
	}

	// Nothing goes unless that is enough
	private bool MakeWay(long length)
	{
		var closed = InTurn();
		if (Length + length - closed.Sum(static one => one.Length) > _most())
			return false;
		foreach (var (number, _, _) in closed.TakeWhile(_ => Length + length > _most()))
			Delete(number);
		return true;
	}

	// Those that have been dealt with, by themselves or along with another, as they are to go. One that stands for others goes after them, as it says
	// that they are closed
	private List<(int Number, DateTime When, long Length)> InTurn() => [.. from held in _bugs.Values
		let closed = held.Bug.Closed ?? (held.Bug.SameAs is { } first ? Find(first)?.Closed : null)
		where closed is not null
		orderby closed.When, held.Bug.SameAs is null
		select (held.Bug.Number, closed.When, held.Length)];

	private List<KeptBug> Following(int number) => [.. _bugs.Values.Select(static held => held.Bug).Where(bug => bug.SameAs == number)];

	private KeptBug Change(KeptBug bug)
	{
		_bugs[bug.Number] = _bugs[bug.Number] with { Bug = bug, Said = Json.Write(Path.Combine(PathOf(bug.Number), Said), bug) };
		return bug;
	}

	private string PathOf(int number) => Path.Combine(_folder, $"{number}");

	private string EvidencePathOf(int number, int evidence) => Path.Combine(PathOf(number), $"evidence-{evidence}");

	private string SealedPathOf(int number, string name) => Path.Combine(PathOf(number), $"{name}.json");

	/// <param name="Said">How many bytes there are of what is written of it, beside its files.</param>
	/// <param name="Sent">How many of those are what the game sent.</param>
	private sealed record Held(KeptBug Bug, long Said, long Sent)
	{
		public long Length => Said + Bug.Files.Concat(Bug.Evidence?.SelectMany(static evidence => evidence.Files) ?? []).Sum(static file => file.Length) + (Bug.Talk?.Sealed ?? 0);

		public static Held Of(KeptBug bug, long said) => new(bug, said, JsonSerializer.SerializeToUtf8Bytes(bug.Bug, FormatJson.Options).Length);
	}
}
