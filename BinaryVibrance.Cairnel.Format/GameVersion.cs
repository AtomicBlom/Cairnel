using System.Text.Json;
using BinaryVibrance.Cairnel.Format.Fields;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>What there is in one version of a game, as whoever made that version says. What is big is in files of its own.</summary>
public sealed record GameVersion
{
	/// <summary>The commit that it was made from.</summary>
	public string? Commit { get; init; }

	/// <summary>The version that came before it.</summary>
	public string? Previous { get; init; }

	/// <summary>What has changed since that one, newest first.</summary>
	public IReadOnlyList<Change> Changes { get; init; } = [];

	/// <summary>The hash of the file that lists everything there is to get to: see <see cref="Thing"/>.</summary>
	public string? Things { get; init; }

	/// <summary>
	/// What to call each kind of thing that a player can get to, by kind. One that isn't in here is only spoken of by events, and
	/// nobody is said to have missed it. Without any, every kind can be got to.
	/// </summary>
	public IReadOnlyDictionary<string, string> Kinds { get; init; } = new Dictionary<string, string>();

	/// <summary>Traits that a session isn't counted with, such as one that says that the game was only being tried out.</summary>
	public IReadOnlyDictionary<string, JsonElement> LeaveOut { get; init; } = new Dictionary<string, JsonElement>();

	public IReadOnlyList<MapFile> Maps { get; init; } = [];

	/// <summary>What the game records, by name, beside what every game does: see <see cref="BuiltIn"/>.</summary>
	public IReadOnlyDictionary<string, EventKind> Events { get; init; } = new Dictionary<string, EventKind>();

	/// <summary>What can be so while somebody plays, such as how hard it is set.</summary>
	public IReadOnlyDictionary<string, Field> Traits { get; init; } = new Dictionary<string, Field>();

	/// <summary>What to ask of the events: see <see cref="Report"/>. Each is kept as it came.</summary>
	public IReadOnlyList<JsonElement> Reports { get; init; } = [];
}
