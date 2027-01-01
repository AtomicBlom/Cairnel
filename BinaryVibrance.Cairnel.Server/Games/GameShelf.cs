using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.People;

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

	/// <summary>Register a game.</summary>
	/// <param name="runner">Who runs it, or null to leave that to whoever has the server.</param>
	/// <returns>Whether there was none of that name before.</returns>
	public bool Add(string name, GameSettings settings, Person? runner)
	{
		if (!IsName(name))
			throw new ArgumentException("No game can be called that.", nameof(name));
		lock (_lock)
		{
			if (Find(name) is not null)
				return false;
			var game = new Game(Path.Combine(_folder, name), settings, _closing);
			if (runner is not null)
				game.Crew.Put(runner.Id, Role.Run);
			_games[name] = game;
			return true;
		}
	}

	/// <summary>Whether a game can be called that. It is the name of a folder as well.</summary>
	public static bool IsName(string name) => Name().IsMatch(name);

	[GeneratedRegex(@"\A[a-z][a-z0-9-]{1,39}\z")]
	private static partial Regex Name();
}
