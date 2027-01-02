using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Server.Pictures;

/// <summary>
/// The pictures that whatever is written about a game can show, each under the hash of what is in it. So a text that has one in it always shows the same,
/// wherever that text goes.
/// </summary>
public sealed partial class PictureStore
{
	/// <summary>The most that one may come to.</summary>
	public const long MostOfOne = 16 << 20;

	// How long one is kept that nothing shows, as what shows it may be on its way, or on somebody's computer
	private static readonly TimeSpan Kept = TimeSpan.FromDays(30);

	private readonly string _folder;
	private readonly Func<long> _most;
	private readonly Func<IEnumerable<string>> _texts;
	private readonly Lock _lock = new();
	private long _coming;

	// With what is on its way
	private long Length => new DirectoryInfo(_folder).EnumerateFiles().Where(static file => file.Extension != ".part").Sum(static file => file.Length) + _coming;

	/// <param name="most">The most that all of them may come to.</param>
	/// <param name="texts">Everything that is written about the game, as it is kept.</param>
	public PictureStore(string folder, Func<long> most, Func<IEnumerable<string>> texts)
	{
		(_folder, _most, _texts) = (folder, most, texts);
		Directory.CreateDirectory(folder);
		foreach (var cut in Directory.EnumerateFiles(folder, "*.part").ToList())
			File.Delete(cut);
	}

	/// <returns>It and its type, or null if there is none.</returns>
	public (Stream Contents, string Type)? Open(string hash)
	{
		if (!Names.IsHash(hash) || !File.Exists(PathOf(hash)))
			return null;
		var file = new FileStream(PathOf(hash), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
		return (file, Media.TypeOf(file));
	}

	/// <summary>Keep a picture.</summary>
	/// <param name="length">How much is coming.</param>
	/// <param name="isStill">Whether its sender may still have it kept, asked once it is all there.</param>
	internal async Task<Taken> Keep(string hash, long length, Stream sent, Func<bool> isStill, CancellationToken cancelled)
	{
		long more;
		lock (_lock)
		{
			// One that is there already takes no more room, and mustn't go now
			var isThere = File.Exists(PathOf(hash));
			if (isThere)
				File.SetLastWriteTimeUtc(PathOf(hash), DateTime.UtcNow);
			else if (Length + length > _most())
			{
				Tidy();
				if (Length + length > _most())
					return Taken.NoRoom;
			}
			_coming += more = isThere ? 0 : length;
		}
		var part = Path.Combine(_folder, $"{Guid.NewGuid():N}.part");
		try
		{
			if (await Incoming.Write(sent, part, MostOfOne, cancelled) is not var (found, _) || found != hash)
				return Taken.Unsound;
			using (var file = File.OpenRead(part))
				if (!Media.TypeOf(file).StartsWith("image/", StringComparison.Ordinal))
					return Taken.Unsound;
			if (!isStill())
				return Taken.Unwelcome;
			lock (_lock)
				File.Move(part, PathOf(hash), overwrite: true);
			return Taken.Yes;
		}
		finally
		{
			File.Delete(part);
			lock (_lock)
				_coming -= more;
		}
	}

	// Let go of what nothing has shown for a while
	private void Tidy()
	{
		var (now, shown) = (DateTime.UtcNow, _texts().SelectMany(static text => Shown().Matches(text)).Select(static match => match.Groups[1].Value).ToHashSet());
		foreach (var file in new DirectoryInfo(_folder).EnumerateFiles().Where(static file => Names.IsHash(file.Name)).ToList())
			if (shown.Contains(file.Name))
				file.LastWriteTimeUtc = now;
			else if (file.LastWriteTimeUtc < now - Kept)
				file.Delete();
	}

	// As the page finds them
	[GeneratedRegex("picture:([0-9a-f]{64})")]
	private static partial Regex Shown();

	// The hash was worked out here, or has been looked at, so it is a name like any other that the server makes up
	private string PathOf(string hash) => Path.Combine(_folder, hash);

	/// <summary>What became of a picture that somebody sent.</summary>
	internal enum Taken
	{
		Yes,
		NoRoom,

		/// <summary>It is no picture, or not the one that they said.</summary>
		Unsound,

		/// <summary>They mayn't any more.</summary>
		Unwelcome,
	}
}
