using System.Globalization;
using System.Text.Json;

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
			var bug = JsonSerializer.Deserialize<KeptBug>(File.ReadAllText(path), Json.Options)!;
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

	/// <summary>A file that came with a bug report, counted from 1, or null if there is none.</summary>
	public Stream? Open(KeptBug bug, int file) =>
		file > 0 && file <= bug.Files.Count ? new FileStream(Path.Combine(PathOf(bug.Number), $"{file}"), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete) : null;

	public bool HasRoomFor(long length)
	{
		lock (_lock)
			return _bugs.Values.Sum(static bug => bug.Files.Sum(static file => file.Length)) + length <= _most();
	}

	/// <summary>A folder to put the files of a new one in, called 1, 2 and so on, until it is kept.</summary>
	public string Prepare() => Directory.CreateDirectory(Path.Combine(_folder, $"{Guid.NewGuid():N}.part")).FullName;

	/// <summary>Keep a bug report. One that is there already, because its sender never heard that it had come, is only found again.</summary>
	/// <param name="prepared">Where its files are.</param>
	/// <returns>It, and whether it is a new one.</returns>
	public (KeptBug Kept, bool IsNew) Keep(Bug bug, IReadOnlyList<BugFile> files, string prepared)
	{
		lock (_lock)
		{
			if (_bugs.Values.FirstOrDefault(kept => kept.Bug.Id == bug.Id) is { } there)
				return (there, false);
			var kept = new KeptBug(_last + 1, DateTime.UtcNow, bug, files);
			// The number first, so that it is never given out again whatever happens next
			File.WriteAllText(Count, kept.Number.ToString(CultureInfo.InvariantCulture));
			_last = kept.Number;
			Json.Write(Path.Combine(prepared, Said), kept);
			Directory.Move(prepared, PathOf(kept.Number));
			_bugs.Add(kept.Number, kept);
			return (kept, true);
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

	private string PathOf(int number) => Path.Combine(_folder, $"{number}");
}
