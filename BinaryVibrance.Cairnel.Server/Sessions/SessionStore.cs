using System.Globalization;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>
/// How a game has been played: a file to each session, under a number, with a line for each thing that happened in it. The first
/// line says which session it is. What is in the rest is only looked at when it is read: see <see cref="SessionCheck"/>.
/// </summary>
public sealed class SessionStore
{
	/// <summary>The most that can be sent at once.</summary>
	public const int MostAtOnce = 256 << 10;

	private const long MostOfOne = 16 << 20;
	private const string Ending = ".jsonl";
	private const string SenderEnding = ".sender.json";

	private readonly string _folder;
	private readonly Func<long> _most;
	private readonly Lock _lock = new();
	private readonly Dictionary<string, KeptSession> _sessions = [];
	private long _length;
	private int _last;

	/// <summary>The files that came with them.</summary>
	public RecordingStore Recordings { get; }

	private string Count => Path.Combine(_folder, "count.txt");

	/// <param name="most">The most that the lines of all of them may come to.</param>
	public SessionStore(string folder, Func<long> most, RecordingStore recordings)
	{
		(_folder, _most, Recordings) = (folder, most, recordings);
		Directory.CreateDirectory(folder);
		foreach (var file in new DirectoryInfo(folder).EnumerateFiles($"*{Ending}"))
		{
			if (!int.TryParse(Path.GetFileNameWithoutExtension(file.Name), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
				continue;
			_last = Math.Max(_last, number);
			var last = file.LastWriteTimeUtc;
			if (SessionLines.Mend(file.FullName) is not var (heading, length))
				continue;
			_sessions[heading.Session] = new KeptSession(number, heading.Session, heading.Copy, heading.Version, length, last, File.Exists(SenderPathOf(number)) ? Json.Read<Sender>(SenderPathOf(number)) : null);
			_length += length;
		}
		if (File.Exists(Count) && int.TryParse(File.ReadAllText(Count), CultureInfo.InvariantCulture, out var counted))
			_last = Math.Max(_last, counted);
	}

	/// <summary>Every session there is, oldest first.</summary>
	public IReadOnlyList<KeptSession> All()
	{
		lock (_lock)
			return [.. _sessions.Values.OrderBy(static kept => kept.Number)];
	}

	/// <summary>When anything last came of how it is played, or null if nothing has.</summary>
	public DateTime? Played
	{
		get
		{
			lock (_lock)
				return _sessions.Count > 0 ? _sessions.Values.Max(static kept => kept.Last) : null;
		}
	}

	public KeptSession? Find(int number)
	{
		lock (_lock)
			return _sessions.Values.FirstOrDefault(kept => kept.Number == number);
	}

	/// <summary>All the lines of a session, or null if there is none of that number.</summary>
	public byte[]? Read(int number)
	{
		lock (_lock)
			return Find(number) is null ? null : File.ReadAllBytes(PathOf(number));
	}

	/// <summary>Add some whole lines to a session, or begin one with them.</summary>
	/// <param name="from">How many bytes of it came before these.</param>
	/// <param name="sender">Which key they came with.</param>
	/// <returns>What came of it, and how many bytes of the session are here now.</returns>
	public (Taken Taken, long Length) Add(string session, long from, ReadOnlyMemory<byte> lines, Sender sender)
	{
		lock (_lock)
		{
			var kept = _sessions.GetValueOrDefault(session);
			if (kept?.IsOpenTo(sender) is false)
				return (Taken.NotTheirs, 0);
			var length = kept?.Length ?? 0;
			if (from != length)
				return (Taken.OutOfPlace, length);
			if (!SessionLines.AreSound(lines))
				return (Taken.Unsound, length);
			if (length + lines.Length > MostOfOne)
				return (Taken.TooLong, length);
			if (_length + lines.Length > (sender.IsTrusted ? _most() : Room.ForStrangers(_most())))
				return (Taken.Full, length);
			if (kept is null)
			{
				if (SessionHeading.In(lines.Span) is not { } heading || heading.Session != session)
					return (Taken.Unsound, 0);
				kept = new KeptSession(_last + 1, session, heading.Copy, heading.Version, 0, default, sender);
				// The number first, so that it is never given out again whatever happens next
				File.WriteAllText(Count, kept.Number.ToString(CultureInfo.InvariantCulture));
				_last = kept.Number;
				Json.Write(SenderPathOf(kept.Number), sender);
			}
			using (var file = new FileStream(PathOf(kept.Number), FileMode.Append, FileAccess.Write, FileShare.Read))
			{
				file.Write(lines.Span);
				// Whoever sent it is about to be told that it is safe here
				file.Flush(flushToDisk: true);
			}
			_length += lines.Length;
			_sessions[session] = kept with { Length = length + lines.Length, Last = DateTime.UtcNow };
			return (Taken.Kept, length + lines.Length);
		}
	}

	/// <summary>Keep a file that came with a session.</summary>
	/// <param name="sender">Which key it came with.</param>
	/// <param name="isStill">Whether its sender may still have it kept, asked once it is all there.</param>
	/// <returns>What came of it, which is <see cref="Taken.OutOfPlace"/> if there is no such session.</returns>
	public async Task<Taken> Keep(string session, string hash, Stream sent, Sender sender, Func<bool> isStill, CancellationToken cancelled)
	{
		if (Kept() is not { } kept)
			return Taken.OutOfPlace;
		if (!kept.IsOpenTo(sender))
			return Taken.NotTheirs;
		var taken = await Recordings.Keep(kept.Number, hash, sent, isStill, cancelled);
		// Somebody may have had the session deleted while this was on its way
		if (Kept()?.Number != kept.Number)
			Recordings.Forget(kept.Number);
		return taken;

		KeptSession? Kept()
		{
			lock (_lock)
				return _sessions.GetValueOrDefault(session);
		}
	}

	/// <summary>Let go of all that was played on a copy of the game.</summary>
	/// <param name="sender">Which key whoever asks for it came with.</param>
	public void Forget(string copy, Sender sender)
	{
		lock (_lock)
			foreach (var kept in _sessions.Values.Where(kept => kept.Copy == copy && kept.IsOpenTo(sender)).ToList())
				Remove(kept);
	}

	/// <summary>Let go of one session.</summary>
	/// <returns>Whether there was one.</returns>
	public bool Delete(int number)
	{
		lock (_lock)
		{
			if (Find(number) is not { } kept)
				return false;
			Remove(kept);
			return true;
		}
	}

	private void Remove(KeptSession kept)
	{
		File.Delete(PathOf(kept.Number));
		File.Delete(SenderPathOf(kept.Number));
		_sessions.Remove(kept.Session);
		_length -= kept.Length;
		Recordings.Forget(kept.Number);
	}

	private string PathOf(int number) => Path.Combine(_folder, $"{number}{Ending}");

	private string SenderPathOf(int number) => Path.Combine(_folder, $"{number}{SenderEnding}");
}
