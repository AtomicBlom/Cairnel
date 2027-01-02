using BinaryVibrance.Cairnel.Server.Logs;
using BinaryVibrance.Cairnel.Server.Pieces;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Openers;
using BinaryVibrance.Cairnel.Server.People;
using BinaryVibrance.Cairnel.Server.Pictures;
using BinaryVibrance.Cairnel.Server.Plans;
using BinaryVibrance.Cairnel.Server.Questions;
using BinaryVibrance.Cairnel.Server.Sessions;
using BinaryVibrance.Cairnel.Server.Settled;
using BinaryVibrance.Cairnel.Server.Talks;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>One game, with all that there is of it in a folder of its own.</summary>
public sealed class Game
{
	private readonly string _folder;
	private readonly string _settings;
	private readonly Lock _lock = new();
	private Kept _kept;

	public string Name { get; }

	public GameSettings Settings => new(_kept.Title, _kept.Room, _kept.Files);

	/// <summary>Who registered it, by their number, or null if that was the owner's key.</summary>
	public long? By => _kept.By;

	public KeyRing Keys { get; }

	public Crew Crew { get; }

	public FileStore Files { get; }

	public VersionStore Versions { get; }

	public SessionStore Sessions { get; }

	public BugStore Bugs { get; }

	public Bookmarks<int> ReadBugs { get; }

	public News News { get; }

	public GroupStore Groups { get; }

	public Bookmarks<string> ReadGroups { get; }

	public SettledStore Settled { get; }

	public PlanStore Plans { get; }

	public QuestionStore Questions { get; }

	public ComputerStore Computers { get; }

	public LogStore Log { get; }

	internal PieceBoard Pieces { get; }

	public PictureStore Pictures { get; }

	public Bookmarks<int> ReadQuestions { get; }

	public OpenerStore Openers { get; }

	/// <summary>How many bytes there are of it all.</summary>
	public long Length => new DirectoryInfo(_folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(static file => file.Exists ? file.Length : 0);

	private Room Room => Settings.Room ?? new Room();

	/// <summary>A game that is there already.</summary>
	public Game(string folder, PeopleStore people, CancellationToken closing) : this(folder, kept: null, people, closing)
	{
	}

	/// <summary>A new one.</summary>
	public Game(string folder, GameSettings settings, long? by, PeopleStore people, CancellationToken closing) : this(folder, new Kept(settings.Title, settings.Room, by, FilesOf(settings)), people, closing)
	{
	}

	private Game(string folder, Kept? kept, PeopleStore people, CancellationToken closing)
	{
		_folder = folder;
		Directory.CreateDirectory(folder);
		Name = Path.GetFileName(folder);
		_settings = Inside("game.json");
		_kept = kept ?? Json.Read<Kept>(_settings);
		if (kept is not null)
			Json.Write(_settings, kept);
		Keys = new KeyRing(Inside("keys.json"));
		Crew = new Crew(Inside("people.json"), people);
		Files = new FileStore(Inside("files"), () => Room.Bytes(Room.Files) - (Versions?.Length ?? 0));
		Versions = new VersionStore(Inside("versions"), Files);
		Sessions = new SessionStore(Inside("sessions"), () => Room.Bytes(Room.Sessions), new RecordingStore(Inside("recordings"), () => Room.Bytes(Room.Recordings)));
		Bugs = new BugStore(Inside("bugs"), () => Room.Bytes(Room.Bugs));
		ReadBugs = new Bookmarks<int>(Inside("read.json"));
		News = new News(closing);
		Groups = new GroupStore(Inside("groups"), Bugs, Inside("groups.json"));
		ReadGroups = new Bookmarks<string>(Inside("read-groups.json"));
		Settled = new SettledStore(Inside("settled"));
		Plans = new PlanStore(Inside("plans"), Settled);
		Questions = new QuestionStore(Inside("questions"), Bugs, Settled, Plans);
		Computers = new ComputerStore(Inside("computers.json"));
		Log = new LogStore(Inside("log.json"));
		Pieces = new PieceBoard(Groups, Questions, Plans, Settled, Bugs, Computers, Log);
		Pictures = new PictureStore(Inside("pictures"), () => Room.Bytes(Room.Pictures), () => TextsIn("bugs", "groups", "questions", "settled", "plans"));
		ReadQuestions = new Bookmarks<int>(Inside("read-questions.json"));
		Openers = new OpenerStore(Inside("openers.json"));

		string Inside(string name) => Path.Combine(folder, name);

		IEnumerable<string> TextsIn(params IEnumerable<string> names) => names.SelectMany(name => Directory.EnumerateFiles(Inside(name), "*.json", SearchOption.AllDirectories)).Append(Inside("log.json")).Where(File.Exists).Select(Read);

		// Whoever writes one in the meantime isn't kept from it
		static string Read(string path)
		{
			try
			{
				using var file = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
				return file.ReadToEnd();
			}
			catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
			{
				// It was deleted in the meantime, and shows nothing any more
				return "";
			}
		}
	}

	/// <summary>Say something else of it.</summary>
	/// <param name="change">What to make of what is said of it now.</param>
	public void Change(Func<GameSettings, GameSettings> change)
	{
		lock (_lock)
		{
			var settings = change(Settings);
			var kept = _kept with { Title = settings.Title, Room = settings.Room, Files = settings.Files is null ? _kept.Files : FilesOf(settings) };
			Json.Write(_settings, kept);
			_kept = kept;
		}
	}

	/// <summary>Whether there is a game in a folder.</summary>
	public static bool IsIn(string folder) => File.Exists(Path.Combine(folder, "game.json"));

	private static string? FilesOf(GameSettings settings) => settings.Files is { Length: > 0 } files ? files : null;

	private sealed record Kept(string Title, Room? Room = null, long? By = null, string? Files = null);
}
