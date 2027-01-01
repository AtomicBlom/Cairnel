namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>A line of a session that isn't counted.</summary>
/// <param name="Line">Which, from 1.</param>
public sealed record Aside(int Line, string Why);
