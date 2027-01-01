using System.Text.Json;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>The map that a run is played on.</summary>
public sealed class RunMap
{
	private readonly string? _name;
	private readonly IReadOnlyDictionary<string, FieldValue> _from = new Dictionary<string, FieldValue>();
	private readonly string? _generator, _fingerprint;

	private RunMap(string name) => _name = name;

	private RunMap(IReadOnlyDictionary<string, FieldValue> from, string generator, string fingerprint) => (_from, _generator, _fingerprint) = (from, generator, fingerprint);

	/// <summary>One that the version has.</summary>
	public static RunMap Named(string name) => new(name);

	/// <summary>One that the game made up.</summary>
	/// <param name="from">Everything that it takes to make the same map again, such as the seed.</param>
	/// <param name="generator">The version of what made it.</param>
	/// <param name="fingerprint">Something that is different for any other map, to tell whether one made again is the same.</param>
	public static RunMap Made(IReadOnlyDictionary<string, FieldValue> from, string generator, string fingerprint) => new(from, generator, fingerprint);

	internal void Write(Utf8JsonWriter writer)
	{
		if (_name is not null)
		{
			writer.WriteStringValue(_name);
			return;
		}
		writer.WriteStartObject();
		writer.WriteStartObject("from");
		foreach (var (name, value) in _from)
		{
			writer.WritePropertyName(name);
			value.Write(writer);
		}
		writer.WriteEndObject();
		writer.WriteString("generator", _generator);
		writer.WriteString("fingerprint", _fingerprint);
		writer.WriteEndObject();
	}
}
