namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>A version together with what its files say, to hold what happened in it against.</summary>
public sealed class KnownVersion
{
	private readonly HashSet<(string Kind, string Name)> _things;
	private readonly HashSet<string> _pieces;

	public GameVersion Version { get; }

	/// <summary>Whether its maps are all in it. A game that makes its maps up has none.</summary>
	public bool HasMaps => Version.Maps.Count > 0;

	public KnownVersion(GameVersion version, IEnumerable<Thing> things, IEnumerable<Map> maps)
	{
		Version = version;
		_things = [.. things.Select(static thing => (thing.Kind, thing.Name))];
		_pieces = [.. maps.SelectMany(static map => map.Pieces).Select(static piece => piece.Name)];
	}

	public bool Has(string kind, string name) => _things.Contains((kind, name));

	public bool HasKind(string kind) => _things.Any(thing => thing.Kind == kind);

	public bool HasPiece(string name) => _pieces.Contains(name);

	public bool HasMap(string name) => Version.Maps.Any(map => map.Name == name);
}
