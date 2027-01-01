using System.Text.Json;
using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Format.Fields;

namespace BinaryVibrance.Cairnel.Tools;

/// <summary>A version of a game, as whoever makes it describes it.</summary>
/// <param name="name">What it is called, which the game says too: see <see cref="Checkout"/>.</param>
public sealed class VersionDraft(string name)
{
	public string Name => name;

	/// <summary>The commit that it is made from.</summary>
	public string? Commit { get; init; }

	/// <summary>The version that came before it.</summary>
	public string? Previous { get; init; }

	/// <summary>What has changed since that one, newest first.</summary>
	public IReadOnlyList<Change> Changes { get; init; } = [];

	/// <summary>Everything that there is to get to.</summary>
	public IReadOnlyList<Thing> Things { get; init; } = [];

	/// <summary>What to call each kind of thing that a player can get to, by kind. One that isn't in here is only spoken of by events.</summary>
	public IReadOnlyDictionary<string, string> Kinds { get; init; } = new Dictionary<string, string>();

	/// <summary>Traits that a session isn't counted with.</summary>
	public IReadOnlyDictionary<string, JsonElement> LeaveOut { get; init; } = new Dictionary<string, JsonElement>();

	/// <summary>Its maps. A game that makes its maps up has none.</summary>
	public IReadOnlyList<DraftMap> Maps { get; init; } = [];

	/// <summary>What the game records, by name.</summary>
	public IReadOnlyDictionary<string, EventKind> Events { get; init; } = new Dictionary<string, EventKind>();

	/// <summary>What can be so while somebody plays, by name.</summary>
	public IReadOnlyDictionary<string, Field> Traits { get; init; } = new Dictionary<string, Field>();

	/// <summary>What to ask of the events: see <see cref="Report"/>. They are JSON, so that they can be in a file of their own.</summary>
	public IReadOnlyList<JsonElement> Reports { get; init; } = [];

	/// <summary>Make of it what is uploaded.</summary>
	public BuiltVersion Build()
	{
		var files = new Dictionary<string, byte[]>();
		var version = new GameVersion
		{
			Commit = Commit,
			Previous = Previous,
			Changes = Changes,
			Things = Things.Count > 0 ? Put(Things) : null,
			Kinds = Kinds,
			LeaveOut = LeaveOut,
			Maps = [.. Maps.Select(map => new MapFile(map.Name, map.Title, Put(new Map(map.Pieces))))],
			Events = Events,
			Traits = Traits,
			Reports = Reports,
		};
		return new BuiltVersion(name, JsonSerializer.SerializeToElement(version, FormatJson.Options), files);

		string Put<T>(T what)
		{
			var file = JsonSerializer.SerializeToUtf8Bytes(what, FormatJson.Options);
			var hash = BuiltVersion.HashOf(file);
			files[hash] = file;
			return hash;
		}
	}
}
