using System.Text.Json;
using BinaryVibrance.Cairnel.Format.Fields;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>
/// Holds the lines of a session against the version that it was played on. What doesn't fit is set aside: it isn't counted, but
/// it isn't lost either, so a slip in a version or a game doesn't cost what was played.
/// </summary>
public sealed class SessionCheck
{
	private static readonly Field Number = new NumberField(), Time = new TimeField(), Word = new WordField();

	private readonly KnownVersion _version;
	// On a map that was made up, whose pieces the version can't know
	private bool _isElsewhere;

	private SessionCheck(KnownVersion version) => (_version, _isElsewhere) = (version, !version.HasMaps);

	/// <summary>Every line that doesn't fit, and why.</summary>
	public static IReadOnlyList<Aside> Of(KnownVersion version, ReadOnlyMemory<byte> lines)
	{
		var check = new SessionCheck(version);
		var aside = new List<Aside>();
		for (var number = 1; !lines.IsEmpty; number++)
		{
			var end = lines.Span.IndexOf((byte)'\n');
			using var line = JsonDocument.Parse(lines[..end]);
			if (check.Line(number, line.RootElement) is { } why)
				aside.Add(new Aside(number, why));
			lines = lines[(end + 1)..];
		}
		return aside;
	}

	private string? Line(int number, JsonElement line)
	{
		try
		{
			return number == 1 ? Heading(line) : Event(line);
		}
		catch (InvalidOperationException)
		{
			// JSON can have half a letter in it, and only reading the word finds that out
			return "One of its letters isn't whole.";
		}
	}

	private string? Heading(JsonElement line) =>
		line.EnumerateObject().Select(said => said.Name switch
		{
			"traits" => Traits(said.Value),
			"ours" => Misses("ours", said.Value, new YesField()),
			var name => SessionHeading.Names.Contains(name) ? null : $"No session says {name}.",
		}).FirstOrDefault(static why => why is not null);

	private string? Event(JsonElement line)
	{
		if (!line.TryGetProperty("event", out var said) || said.ValueKind != JsonValueKind.String)
			return "It doesn't say which event it is.";
		var name = said.GetString()!;
		if (!BuiltIn.Events.TryGetValue(name, out var own) & !_version.Version.Events.TryGetValue(name, out var kind))
			return $"The version has no event called {name}.";
		if (!line.TryGetProperty("time", out _))
			return "It doesn't say when it was.";
		// Where a run is played is known before the rest of its first line is looked at
		if (name == BuiltIn.Began)
			_isElsewhere = !_version.HasMaps || (line.TryGetProperty("map", out var map) && map.ValueKind == JsonValueKind.Object);
		if (own?.FirstOrDefault(needed => needed is not ("map" or "how") && !line.TryGetProperty(needed, out _)) is { } missing)
			return $"It doesn't say {missing}.";
		foreach (var part in line.EnumerateObject())
		{
			var why = BuiltIn.Names.Contains(part.Name) || own?.Contains(part.Name) is true ? Part(part.Name, part.Value, line)
				: kind?.Fields?.GetValueOrDefault(part.Name) is { } field ? Misses(part.Name, part.Value, field)
				: $"The event {name} has no field called {part.Name}.";
			if (why is not null)
				return why;
		}
		return null;
	}

	/// <summary>Look at what means the same in every game.</summary>
	private string? Part(string name, JsonElement value, JsonElement line) => name switch
	{
		"time" => Misses(name, value, Time),
		"x" or "y" or "z" => Misses(name, value, Number),
		"player" => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var player) && player > 0 ? null : "A player is counted from 1.",
		"run" => value.ValueKind == JsonValueKind.String && Names.IsId(value.GetString()!) ? null : "A run is 32 letters and numbers, from 0 to 9 and a to f.",
		"piece" => Misses(name, value, Word) ?? (_isElsewhere || _version.HasPiece(value.GetString()!) ? null : $"No map has a piece called {value.GetString()}."),
		"kind" or "how" => Misses(name, value, Word),
		"thing" => Misses(name, value, Word) ?? (line.GetProperty("kind") is { ValueKind: JsonValueKind.String } kind ? Misses(name, value, new ThingField(kind.GetString()!)) : null),
		"map" => Map(value),
		"traits" => Traits(value),
		_ => null,
	};

	/// <summary>A run is on a map of the version, or says what its own was made from.</summary>
	private string? Map(JsonElement map)
	{
		if (map.ValueKind == JsonValueKind.String)
			return _version.HasMap(map.GetString()!) ? null : $"The version has no map called {map.GetString()}.";
		if (map.ValueKind != JsonValueKind.Object || !map.TryGetProperty("from", out _))
			return "A map is the name of one that the version has, or says what it was made from.";
		return map.EnumerateObject().Select(static said => said.Name switch
		{
			"from" => null,
			"generator" or "fingerprint" => said.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number ? null : $"The {said.Name} of a map is a word or a number.",
			_ => $"No map says {said.Name}.",
		}).FirstOrDefault(static why => why is not null);
	}

	private string? Traits(JsonElement traits) => traits.ValueKind != JsonValueKind.Object ? "The traits are a name and a value for each."
		: traits.EnumerateObject().Select(trait => _version.Version.Traits.GetValueOrDefault(trait.Name) is { } field ? Misses(trait.Name, trait.Value, field) : $"The version has no trait called {trait.Name}.")
			.FirstOrDefault(static why => why is not null);

	private string? Misses(string name, JsonElement value, Field field) => field.Misses(value, _version) is { } missed ? $"What it says of {name} isn't {missed}." : null;
}
