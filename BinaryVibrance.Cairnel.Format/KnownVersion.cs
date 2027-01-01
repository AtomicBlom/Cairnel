namespace BinaryVibrance.Cairnel.Format;

/// <summary>A version together with what its files say, to hold what happened in it against.</summary>
public sealed class KnownVersion
{
	private readonly Dictionary<(string Kind, string Name), Thing> _things = [];
	private readonly HashSet<string> _pieces;

	public GameVersion Version { get; }

	/// <summary>Whether its maps are all in it. A game that makes its maps up has none.</summary>
	public bool HasMaps => Version.Maps.Count > 0;

	public KnownVersion(GameVersion version, IEnumerable<Thing> things, IEnumerable<Map> maps)
	{
		Version = version;
		foreach (var thing in things)
			_things[(thing.Kind, thing.Name)] = thing;
		_pieces = [.. maps.SelectMany(static map => map.Pieces).Select(static piece => piece.Name)];
	}

	public bool Has(string kind, string name) => _things.ContainsKey((kind, name));

	public bool HasKind(string kind) => _things.Keys.Any(thing => thing.Kind == kind);

	/// <summary>Whether it has anything that is like this.</summary>
	public bool HasAny(Report.Like like) => _things.Values.Any(thing => (like.Kind ?? thing.Kind) == thing.Kind && (like.Name ?? thing.Name) == thing.Name && (like.Group ?? thing.Group) == thing.Group);

	/// <summary>The things that another version hasn't got, or has as something else, so that what happened with them there isn't what happens here.</summary>
	public IEnumerable<Thing> NotIn(KnownVersion other) => _things.Values.Where(thing =>
		(other._things.GetValueOrDefault((thing.Kind, thing.Name)) ?? (thing.Was is { } was ? other._things.GetValueOrDefault((thing.Kind, was)) : null))?.Revision != thing.Revision);

	/// <summary>The events that mean something else in another version.</summary>
	public IEnumerable<string> MeantOtherwiseIn(KnownVersion other) => Version.Events.Where(kind => other.Version.Events.TryGetValue(kind.Key, out var then) && then.Means != kind.Value.Means).Select(static kind => kind.Key);

	public bool HasPiece(string name) => _pieces.Contains(name);

	public bool HasMap(string name) => Version.Maps.Any(map => map.Name == name);
}
