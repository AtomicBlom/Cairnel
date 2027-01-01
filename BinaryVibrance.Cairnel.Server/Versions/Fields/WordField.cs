using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Versions.Fields;

/// <summary>A few letters, such as a name that the game has for something.</summary>
public sealed record WordField : Field
{
	private const int Longest = 200;

	public override string? Misses(JsonElement value, KnownVersion version) =>
		value.ValueKind == JsonValueKind.String && value.GetString()!.Length <= Longest ? null : $"a word of at most {Longest} letters";
}
