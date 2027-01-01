namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>Something that a player can get to. A version's file of them is a list of these.</summary>
/// <param name="Kind">What sort of thing it is, in the game's own words.</param>
/// <param name="Name">What events call it. No other of its kind has the same.</param>
/// <param name="Piece">Where it is, if it is always in the same place.</param>
/// <param name="Group">What it is a part of, such as an area.</param>
/// <param name="Was">What an earlier version called it.</param>
/// <param name="Revision">Raised when it has changed so much that what happened before shouldn't be added to what happens now.</param>
public sealed record Thing(string Kind, string Name, string Title, string? Piece = null, double? X = null, double? Y = null, double? Z = null, string? Group = null, string? Was = null, int Revision = 1);
