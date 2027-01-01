using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>Every game that is registered.</summary>
public sealed partial class GameShelf
{
	private readonly string _folder;
	private readonly CancellationToken _closing;
	private readonly Lock _lock = new();
	private readonly ConcurrentDictionary<string, Game> _games = new(StringComparer.Ordinal);

	/// <param name="closing">Says when the server closes, so that nobody who listens to it keeps it open.</param>
	public GameShelf(string folder, CancellationToken closing)
	{
		(_folder, _closing) = (folder, closing);
		Directory.CreateDirectory(folder);
		foreach (var game in Directory.EnumerateDirectories(folder).Where(Game.IsIn))
			_games[Path.GetFileName(game)] = new Game(game, settings: null, closing);
	}

	public IReadOnlyList<Game> All() => [.. _games.Values.OrderBy(static game => game.Name, StringComparer.Ordinal)];

	public Game? Find(string name) => _games.GetValueOrDefault(name);

	/// <summary>Register a game, or change what is said of one.</summary>
	/// <returns>Whether it is a new one, or null if none can be called that.</returns>
	public bool? Put(string name, GameSettings settings)
	{
		// It is the name of a folder as well
		if (!Name().IsMatch(name))
			return null;
		lock (_lock)
		{
			if (Find(name) is { } there)
			{
				there.Settings = settings;
				return false;
			}
			_games[name] = new Game(Path.Combine(_folder, name), settings, _closing);
			return true;
		}
	}

	[GeneratedRegex(@"\A[a-z][a-z0-9-]{1,39}\z")]
	private static partial Regex Name();
}
