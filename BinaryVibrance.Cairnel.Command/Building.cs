namespace BinaryVibrance.Cairnel.Command;

/// <summary>What whoever builds something gets to do, and what they have to tell each other.</summary>
/// <param name="folder">Where the command was given, which is the name that a piece is taken under.</param>
internal sealed class Building(Server server, Telling telling, string folder)
{
	private const int MostLines = 50;

	private static readonly string Computer = Environment.MachineName;

	private string Here => Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));

	/// <summary>What whoever builds here goes by in the log.</summary>
	private string Who => $"{Here} on {Computer}";

	/// <summary>Say what each computer has.</summary>
	public async Task ListComputers()
	{
		var all = await server.Get<List<Computer>>("computers");
		foreach (var one in all)
			telling.Say($"{one.Name}: {(one.Has.Count > 0 ? Telling.Flat(string.Join(", ", one.Has)) : "nothing special")}");
		if (all.Count == 0)
			telling.Say("No computer has said what it has.");
	}

	/// <summary>Say what this computer has, and that it has nothing else.</summary>
	public async Task Have(IReadOnlyList<string> things)
	{
		var its = await server.Ask<Computer>(HttpMethod.Put, $"computers/{Uri.EscapeDataString(Computer)}", new { has = things });
		telling.Say($"{its.Name} has {(its.Has.Count > 0 ? string.Join(", ", its.Has) : "nothing that a piece of work would need")}.");
	}

	public async Task Forget(string computer) => await server.Do(HttpMethod.Delete, $"computers/{Uri.EscapeDataString(computer)}");

	/// <summary>Begin on a piece of work.</summary>
	public async Task Take(string name) => await Show(await server.Ask<Handed>(HttpMethod.Post, "pieces/taken", new { folder = Here, computer = Computer, name = Topic.NameOf(name) }));

	/// <summary>Begin on the one that goes before the others, if any can be taken.</summary>
	public async Task<bool> TakeFirst()
	{
		if (await server.AskFor<Handed>("pieces/taken", new { folder = Here, computer = Computer }) is not { } handed)
			return false;
		await Show(handed);
		return true;
	}

	/// <summary>Say why none can be taken now.</summary>
	public async Task SayWhyNone()
	{
		var ready = (await Pieces()).Where(static piece => piece.Is(GroupText.Ready)).ToList();
		telling.Say(ready.Count > 0 ? "No group can be taken now." : "No group is ready.");
		foreach (var piece in ready)
			telling.Line(piece);
	}

	/// <summary>Say what a piece that is ready still waits for, if it does.</summary>
	public async Task SayWaits(string name)
	{
		if ((await Pieces()).FirstOrDefault(piece => piece.Name == name) is { Waits: not null } its)
			telling.Line(its);
	}

	public async Task<IReadOnlyList<SeenPiece>> Pieces() => await server.Get<List<SeenPiece>>($"pieces?on={Uri.EscapeDataString(Computer)}");

	/// <summary>Write something down for others that build something.</summary>
	/// <param name="piece">The piece whose builder it is for, or null if it is for everybody.</param>
	/// <param name="isForNow">Whether it goes until somebody takes it back.</param>
	public async Task Tell(string? piece, bool isForNow, string text)
	{
		var told = await server.Ask<Numbered>(HttpMethod.Post, "log", new { text, piece = piece is null ? null : Topic.NameOf(piece), isForNow, @as = Who });
		telling.Say(isForNow ? $"It goes for everybody now. Once it doesn't any more: cairnel over {told.Id}"
			: piece is null ? "Everybody who builds something now has to read it before they are done." : $"Whoever builds {piece} has to read it before they are done, and whoever takes it later.");
	}

	public async Task End(int id) => await server.Do(HttpMethod.Put, $"log/{id}/over");

	/// <summary>Show what has come since somebody began on a piece, or since they looked last.</summary>
	/// <param name="name">Which piece, or null for those that are built here.</param>
	public async Task News(string? name)
	{
		var building = (await Pieces()).Where(static piece => piece.Built is not null).ToList();
		var those = name is null ? building.FindAll(IsHere) : building.FindAll(piece => piece.Name == name);
		if (those.Count == 0)
			throw new Trouble(name is null ? "Nothing is being built in this folder. Say which piece you mean: cairnel news <piece>" : $"Nobody builds {name} now, so there is nothing new for them.");
		foreach (var piece in those)
		{
			var news = await server.Get<List<Told>>($"pieces/{piece.Name}/news");
			telling.Say(news.Count > 0 ? $"# New for whoever builds {piece.Name}" : $"Nothing is new for whoever builds {piece.Name}.");
			telling.Whole(news);
			// Whoever only looks at what there is for somebody else hasn't read it for them
			if (IsHere(piece) || piece.Built!.Folder is null)
				await server.Do(HttpMethod.Put, $"pieces/{piece.Name}/news", new { read = news.Select(static one => one.Id) });
		}
		var standing = (await server.Get<List<LogLine>>("log")).Where(static line => line is { Is: "now" or "onlyFixes", IsOver: false }).ToList();
		if (standing.Count == 0)
			return;
		telling.Say("\n# What goes for everybody now");
		standing.ForEach(telling.Line);
	}

	/// <summary>Show what happened last, the newest at the end.</summary>
	public async Task ListLog(string? plan, string? piece, string? computer)
	{
		var only = new (string By, string? What)[] { ("plan", plan), ("piece", piece), ("on", computer) }.Where(static one => one.What is not null).Select(static one => $"&{one.By}={Uri.EscapeDataString(one.What!)}");
		var lines = (await server.Get<List<LogLine>>($"log?most={MostLines}{string.Concat(only)}")).AsEnumerable().Reverse().ToList();
		lines.ForEach(telling.Line);
		if (lines.Count == 0)
			telling.Say("Nothing so far.");
	}

	// It as a whole, as whoever builds it knows nothing else
	private async Task Show(Handed handed)
	{
		var text = handed.Group.Text.ReplaceLineEndings("\n");
		telling.Whole(handed.Group with { Text = text });
		foreach (var part in GroupText.PartsOf(text))
			if ((await Plan.With(server, part)).Part?.Page is { } page)
				telling.Whole(part, page);
		if (handed.Told.Count > 0)
			telling.Say("# What you have to know");
		telling.Whole(handed.Told);
		telling.Say("Before you merge, and before you say that it is fixed, see what has come since: cairnel news");
	}

	/// <summary>Whether a piece is being built in this folder, on this computer.</summary>
	public bool IsHere(SeenPiece piece) => piece.Built is { } built && built.Folder == Here && Computer.Equals(built.Computer, StringComparison.OrdinalIgnoreCase);
}
