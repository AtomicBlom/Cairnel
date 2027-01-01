using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Versions.Fields;

namespace BinaryVibrance.Cairnel.Server.Versions;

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

	public IReadOnlyList<MapFile> Maps { get; init; } = [];

	/// <summary>What the game records, by name, beside what every game does: see <see cref="BuiltIn"/>.</summary>
	public IReadOnlyDictionary<string, EventKind> Events { get; init; } = new Dictionary<string, EventKind>();

	/// <summary>What can be so while somebody plays, such as how hard it is set.</summary>
	public IReadOnlyDictionary<string, Field> Traits { get; init; } = new Dictionary<string, Field>();

	/// <summary>What to ask of the events. Each has an <c>id</c> and a <c>title</c>, and the rest is kept as it is.</summary>
	public IReadOnlyList<JsonElement> Reports { get; init; } = [];
}
