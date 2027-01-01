namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>What its owner says of a game.</summary>
public sealed record GameSettings(string Title, Room? Room = null);
