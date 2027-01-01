using System.Text.Json;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>
/// Something that happened in a session. The game's version says which events there are and what fields each has, such as
/// <c>new GameEvent("fight", 61.8) { ["foe"] = "heron", ["outcome"] = "won" }</c>.
/// </summary>
/// <param name="name">What the version calls it.</param>
/// <param name="time">When it was, in seconds since the session began.</param>
public sealed class GameEvent(string name, double time)
{
	private readonly List<(string Name, FieldValue Value)> _fields = [];
	private RunMap? _map;
	private IReadOnlyDictionary<string, FieldValue>? _traits;

	public Place? Place { get; init; }

	/// <summary>Which player it was, counted from 1, if there are several.</summary>
	public int? Player { get; init; }

	/// <summary>The run that it was in, if that isn't the one that began last.</summary>
	public string? Run { get; init; }

	/// <summary>A field of the game's own.</summary>
	public FieldValue this[string field]
	{
		set => _fields.Add((field, value));
	}

	/// <summary>Somebody was here. Every few seconds is often enough to see the way that they went.</summary>
	public static GameEvent At(double time, Place place) => new("at", time) { Place = place };

	/// <summary>Somebody got to a thing that the version has.</summary>
	public static GameEvent Reached(double time, string kind, string thing, Place? place = null) => new("reached", time) { Place = place, ["kind"] = kind, ["thing"] = thing };

	/// <summary>A run began, or goes on in this session.</summary>
	/// <param name="run">What it goes by: a new <see cref="Id"/>, or the same as before if it goes on or is somebody else's as well.</param>
	public static GameEvent Began(double time, string run, RunMap? map = null) => new("began", time) { Run = run, _map = map };

	/// <summary>A run is over.</summary>
	public static GameEvent Ended(double time, string run, string? how = null)
	{
		var ended = new GameEvent("ended", time) { Run = run };
		if (how is not null)
			ended["how"] = how;
		return ended;
	}

	/// <summary>Some traits are something else from now on. The rest are as they were.</summary>
	public static GameEvent Changed(double time, IReadOnlyDictionary<string, FieldValue> traits) => new("traits", time) { _traits = traits };

	internal void Write(Utf8JsonWriter writer)
	{
		writer.WriteStartObject();
		writer.WriteString("event", name);
		writer.WritePropertyName("time");
		FieldValue.Write(writer, time);
		if (Place is { } place)
		{
			writer.WriteString("piece", place.Piece);
			Write(writer, "x", place.X);
			Write(writer, "y", place.Y);
			Write(writer, "z", place.Z);
		}
		if (Player is { } player)
			writer.WriteNumber("player", player);
		if (Run is not null)
			writer.WriteString("run", Run);
		if (_map is not null)
		{
			writer.WritePropertyName("map");
			_map.Write(writer);
		}
		if (_traits is not null)
			Write(writer, "traits", _traits);
		foreach (var (field, value) in _fields)
		{
			writer.WritePropertyName(field);
			value.Write(writer);
		}
		writer.WriteEndObject();
	}

	internal static void Write(Utf8JsonWriter writer, string name, IReadOnlyDictionary<string, FieldValue> values)
	{
		writer.WriteStartObject(name);
		foreach (var (key, value) in values)
		{
			writer.WritePropertyName(key);
			value.Write(writer);
		}
		writer.WriteEndObject();
	}

	private static void Write(Utf8JsonWriter writer, string name, double? number)
	{
		if (number is not { } said)
			return;
		writer.WritePropertyName(name);
		FieldValue.Write(writer, said);
	}
}
