namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>What is in a map's file: the pieces that it is made of.</summary>
public sealed record Map(IReadOnlyList<Piece> Pieces);
