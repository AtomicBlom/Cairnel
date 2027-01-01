using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

/// <summary>What a field of an event, or a trait, can hold.</summary>
[JsonConverter(typeof(FieldConverter))]
public abstract record Field
{
	/// <summary>Hold a value against it.</summary>
	/// <returns>What it isn't and ought to be, such as "a number", or null if it fits.</returns>
	public abstract string? Misses(JsonElement value, KnownVersion version);

	/// <summary>The kinds of thing that it speaks of.</summary>
	public virtual IEnumerable<string> Kinds => [];
}
