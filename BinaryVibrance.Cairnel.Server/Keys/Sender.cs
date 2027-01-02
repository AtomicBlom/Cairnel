using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Which key something came with. It is the server that says so, as a game could say anything.</summary>
/// <param name="Key">What the key goes by among those of the game.</param>
/// <param name="IsTrusted">Whether it was one that is only on the computers of whoever makes the game.</param>
/// <param name="IsProgram">
/// Whether it was one for a program that works on the game and reports what it finds, and not for the game itself. It is only written down if so, as a
/// server from before there were any can't read it.
/// </param>
public sealed record Sender(int Key, bool IsTrusted, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IsProgram = false);
