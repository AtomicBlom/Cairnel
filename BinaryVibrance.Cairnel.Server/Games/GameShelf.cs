using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.People;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>Every game that is registered.</summary>
public sealed partial class GameShelf
{
	// Each may fill its room, and all of them are on one disk
	private const int MostOfOnePerson = 10;

	private readonly string _folder;
	private readonly PeopleStore _people;
	private readonly CancellationToken _closing;
	private readonly Lock _lock = new();
	private readonly ConcurrentDictionary<string, Game> _games = new(StringComparer.Ordinal);

	/// <param name="closing">Says when the server closes, so that nobody who listens to it keeps it open.</param>
	public GameShelf(string folder, PeopleStore people, ILogger logger, CancellationToken closing)
	{
		(_folder, _people, _closing) = (folder, people, closing);
		Directory.CreateDirectory(folder);
		foreach (var game in Directory.EnumerateDirectories(folder).Where(Game.IsIn))
		{
			try
			{
				_games[Path.GetFileName(game)] = new Game(game, people, closing);
			}
			catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
			{
				// The others are still there for everybody
				logger.LogError(e, "The game {Game} can't be read, and is left out until that is put right.", Path.GetFileName(game));
			}
		}
	}

	public IReadOnlyList<Game> All() => [.. _games.Values.OrderBy(static game => game.Name, StringComparer.Ordinal)];

	public Game? Find(string name) => _games.GetValueOrDefault(name);

	/// <summary>Register a game.</summary>
	/// <param name="runner">Who runs it, or null to leave that to whoever has the server.</param>
	public Registered Add(string name, GameSettings settings, Person? runner)
	{
		if (!IsName(name))
			throw new ArgumentException("No game can be called that.", nameof(name));
		lock (_lock)
		{
			var folder = Path.Combine(_folder, name);
			// One that couldn't be read is there as well
			if (Directory.Exists(folder))
				return Registered.Taken;
			if (runner is { IsOwner: false } && _games.Values.Count(game => game.By == runner.Id) >= MostOfOnePerson)
				return Registered.TooMany;
			var game = new Game(folder, settings, runner?.Id, _people, _closing);
			if (runner is not null)
				game.Crew.Put(runner, Role.Run);
			_games[name] = game;
			return Registered.Yes;
		}
	}

	/// <summary>Whether a game can be called that. It is the name of a folder as well.</summary>
	public static bool IsName(string name) => Name().IsMatch(name);

	[GeneratedRegex(@"\A[a-z][a-z0-9-]{1,39}\z")]
	private static partial Regex Name();
}
