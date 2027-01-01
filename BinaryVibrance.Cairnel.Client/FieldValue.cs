using System.Text.Json;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>What a field of an event or a trait says: a word, a number, whether something is so, or several words or numbers.</summary>
public readonly struct FieldValue
{
	private readonly object? _what;

	private FieldValue(object? what) => _what = what;

	public static implicit operator FieldValue(string word) => new(word);

	public static implicit operator FieldValue(double number) => new(number);

	public static implicit operator FieldValue(bool isSo) => new(isSo);

	public static implicit operator FieldValue(string[] words) => new(words);

	public static implicit operator FieldValue(double[] numbers) => new(numbers);

	internal void Write(Utf8JsonWriter writer)
	{
		switch (_what)
		{
			case string word:
				writer.WriteStringValue(word);
				break;
			case double number:
				Write(writer, number);
				break;
			case bool isSo:
				writer.WriteBooleanValue(isSo);
				break;
			case string[] words:
				writer.WriteStartArray();
				foreach (var word in words)
					writer.WriteStringValue(word);
				writer.WriteEndArray();
				break;
			case double[] numbers:
				writer.WriteStartArray();
				foreach (var number in numbers)
					Write(writer, number);
				writer.WriteEndArray();
				break;
			default:
				writer.WriteNullValue();
				break;
		}
	}

	/// <summary>Write a number. What isn't one is written as nothing, so that the server sets the line aside, and the game goes on.</summary>
	internal static void Write(Utf8JsonWriter writer, double number)
	{
		if (double.IsFinite(number))
			writer.WriteNumberValue(number);
		else
			writer.WriteNullValue();
	}
}
