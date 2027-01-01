using System.Text.Json;
using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Format.Fields;

/// <summary>What a field of an event, or a trait, can hold.</summary>
[JsonConverter(typeof(FieldConverter))]
public abstract record Field
{
	/// <summary>A few letters, such as a name that the game has for something. Not for what players write.</summary>
	public static Field Word { get; } = new WordField();

	public static Field Number { get; } = new NumberField();

	/// <summary>Seconds.</summary>
	public static Field Time { get; } = new TimeField();

	/// <summary>Whether something is so.</summary>
	public static Field Yes { get; } = new YesField();

	/// <summary>A file that the game sends beside the session.</summary>
	public static Field Recording { get; } = new RecordingField();

	public static Field OneOf(params IReadOnlyList<string> words) => new OneOfField(words);

	/// <summary>The name of a thing of some kind.</summary>
	public static Field Thing(string kind) => new ThingField(kind);

	/// <summary>Any number of something else.</summary>
	public static Field Several(Field of) => new SeveralField(of);

	/// <summary>The kinds of thing that it speaks of.</summary>
	public virtual IEnumerable<string> Kinds => [];

	/// <summary>Hold a value against it.</summary>
	/// <returns>What it isn't and ought to be, such as "a number", or null if it fits.</returns>
	public abstract string? Misses(JsonElement value, KnownVersion version);

	/// <summary>Write it as a version says it.</summary>
	internal abstract void Write(Utf8JsonWriter writer);
}
