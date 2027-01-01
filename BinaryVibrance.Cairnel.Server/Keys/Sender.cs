namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Which key something came with. It is the server that says so, as a game could say anything.</summary>
/// <param name="Key">What the key goes by among those of the game.</param>
/// <param name="IsTrusted">Whether it was one that is only on the computers of whoever makes the game.</param>
public sealed record Sender(int Key, bool IsTrusted);
