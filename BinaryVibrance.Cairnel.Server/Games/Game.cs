using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.People;
using BinaryVibrance.Cairnel.Server.Sessions;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>One game, with all that there is of it in a folder of its own.</summary>
public sealed class Game
{
	private readonly string _folder;
	private readonly string _settings;

	public string Name { get; }

	public GameSettings Settings
	{
		get;
		set => Json.Write(_settings, field = value);
	}

	public KeyRing Keys { get; }

	public Crew Crew { get; }

	public FileStore Files { get; }

	public VersionStore Versions { get; }

	public SessionStore Sessions { get; }

	public BugStore Bugs { get; }

	public News News { get; }

	public GroupStore Groups { get; }

	/// <summary>How many bytes there are of it all.</summary>
	public long Length => new DirectoryInfo(_folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(static file => file.Exists ? file.Length : 0);

	private Room Room => Settings.Room ?? new Room();

	/// <param name="settings">What the owner has just said of it, or null if it is there already.</param>
	public Game(string folder, GameSettings? settings, CancellationToken closing)
	{
		_folder = folder;
		Directory.CreateDirectory(folder);
		Name = Path.GetFileName(folder);
		_settings = Inside("game.json");
		Settings = settings ?? Json.Read<GameSettings>(_settings);
		Keys = new KeyRing(Inside("keys.json"));
		Crew = new Crew(Inside("people.json"));
		Files = new FileStore(Inside("files"), () => Room.Bytes(Room.Files));
		Versions = new VersionStore(Inside("versions"), Files);
		Sessions = new SessionStore(Inside("sessions"), () => Room.Bytes(Room.Sessions), new RecordingStore(Inside("recordings"), () => Room.Bytes(Room.Recordings)));
		Bugs = new BugStore(Inside("bugs"), () => Room.Bytes(Room.Bugs));
		News = new News(closing);
		Groups = new GroupStore(Inside("groups.json"));

		string Inside(string name) => Path.Combine(folder, name);
	}

	/// <summary>Whether there is a game in a folder.</summary>
	public static bool IsIn(string folder) => File.Exists(Path.Combine(folder, "game.json"));
}
