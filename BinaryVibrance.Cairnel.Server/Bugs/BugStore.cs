using System.Globalization;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>
/// The bug reports of a game, each in a folder under its number. Once there is no room it takes no more, rather than lose one that
/// nobody has dealt with.
/// </summary>
public sealed class BugStore
{
	/// <summary>The most that one may come to, files and all.</summary>
	public const long MostOfOne = 80 << 20;

	// Four digits from the start, as shorter numbers are easily taken for others
	private const int First = 1001;
	private const string Said = "bug.json";

	/// <summary>The most times that one can be tried.</summary>
	public const int MostEvidence = 20;

	private readonly string _folder;
	private readonly Func<long> _most;
	private readonly Lock _lock = new();
	private readonly SortedDictionary<int, KeptBug> _bugs = [];
	private int _last;

	private string Count => Path.Combine(_folder, "count.txt");

	/// <param name="most">The most that all of them may come to. What is being sent just then may go a little over.</param>
	public BugStore(string folder, Func<long> most)
	{
		(_folder, _most) = (folder, most);
		Directory.CreateDirectory(folder);
		foreach (var cut in Directory.EnumerateDirectories(folder, "*.part").ToList())
			Directory.Delete(cut, recursive: true);
		foreach (var path in Directory.EnumerateFiles(folder, Said, SearchOption.AllDirectories))
		{
			var bug = Json.Read<KeptBug>(path);
			_bugs[bug.Number] = bug;
		}
		var counted = File.Exists(Count) && int.TryParse(File.ReadAllText(Count), CultureInfo.InvariantCulture, out var last) ? last : First - 1;
		_last = Math.Max(counted, _bugs.Keys.LastOrDefault());
	}

	/// <summary>Every bug report there is, oldest first.</summary>
	public IReadOnlyList<KeptBug> All()
	{
		lock (_lock)
			return [.. _bugs.Values];
	}

	public KeptBug? Find(int number)
	{
		lock (_lock)
			return _bugs.GetValueOrDefault(number);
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

	public bool HasRoomFor(long length)
	{
		lock (_lock)
			return _bugs.Values.Sum(static bug => bug.Files.Concat(bug.Evidence?.SelectMany(static evidence => evidence.Files) ?? []).Sum(static file => file.Length)) + length <= _most();
	}

	/// <summary>A folder to put the files of a new one in, called 1, 2 and so on, until it is kept.</summary>
	public string Prepare() => Directory.CreateDirectory(Path.Combine(_folder, $"{Guid.NewGuid():N}.part")).FullName;

	/// <summary>Keep a bug report. One that is there already, because its sender never heard that it had come, is only found again.</summary>
	/// <param name="sender">Which key it came with.</param>
	/// <param name="prepared">Where its files are.</param>
	/// <returns>It, and whether it is a new one.</returns>
	public (KeptBug Kept, bool IsNew) Keep(Bug bug, IReadOnlyList<BugFile> files, Sender sender, string prepared)
	{
		lock (_lock)
		{
			if (_bugs.Values.FirstOrDefault(kept => kept.Bug.Id == bug.Id) is { } there)
				return (there, false);
			var kept = new KeptBug(_last + 1, DateTime.UtcNow, bug, files, sender);
			// The number first, so that it is never given out again whatever happens next
			File.WriteAllText(Count, kept.Number.ToString(CultureInfo.InvariantCulture));
			_last = kept.Number;
			Json.Write(Path.Combine(prepared, Said), kept);
			Directory.Move(prepared, PathOf(kept.Number));
			_bugs.Add(kept.Number, kept);
			return (kept, true);
		}
	}

	/// <summary>Say that a bug report is to be dealt with, though nobody vouches for where it came from.</summary>
	/// <returns>Whether there is one of that number.</returns>
	public bool Confirm(int number, string? by)
	{
		lock (_lock)
		{
			if (!_bugs.TryGetValue(number, out var bug))
				return false;
			if (bug.IsVouchedFor)
				return true;
			Change(bug with { Confirmed = new Confirmation(DateTime.UtcNow, by) });
			return true;
		}
	}

	/// <summary>Write down what whoever sorts bug reports made of one.</summary>
	/// <returns>It as it is now, or null if there is none of that number.</returns>
	public KeptBug? Sort(int number, SortingChange change)
	{
		lock (_lock)
			return _bugs.TryGetValue(number, out var bug) ? Change(bug with { Sorting = (bug.Sorting ?? Sorting.None).With(change) }) : null;
	}

	/// <summary>Keep what was found when a bug report was tried.</summary>
	/// <param name="prepared">Where its files are.</param>
	/// <returns>It as it is now, or null if it isn't there any more, or has been tried as often as it can be.</returns>
	public KeptBug? Keep(int number, string? by, Finding finding, IReadOnlyList<BugFile> files, string prepared)
	{
		lock (_lock)
		{
			if (!_bugs.TryGetValue(number, out var bug) || bug.Evidence is { Count: >= MostEvidence })
				return null;
			var evidence = new Evidence(DateTime.UtcNow, finding, files, by);
			var folder = EvidencePathOf(number, (bug.Evidence?.Count ?? 0) + 1);
			// Left by a time when the server was stopped before it had written the rest
			if (Directory.Exists(folder))
				Directory.Delete(folder, recursive: true);
			Directory.Move(prepared, folder);
			return Change(bug with { Evidence = [.. bug.Evidence ?? [], evidence] });
		}
	}

	/// <summary>Let go of a bug report that has been dealt with.</summary>
	/// <returns>Whether there was one.</returns>
	public bool Delete(int number)
	{
		lock (_lock)
		{
			if (!_bugs.ContainsKey(number))
				return false;
			Directory.Delete(PathOf(number), recursive: true);
			return _bugs.Remove(number);
		}
	}

	private KeptBug Change(KeptBug bug)
	{
		Json.Write(Path.Combine(PathOf(bug.Number), Said), bug);
		return _bugs[bug.Number] = bug;
	}

	private string PathOf(int number) => Path.Combine(_folder, $"{number}");

	private string EvidencePathOf(int number, int evidence) => Path.Combine(PathOf(number), $"evidence-{evidence}");
}
