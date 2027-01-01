using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Tools;

/// <summary>A map of a version that is being described.</summary>
public sealed record DraftMap(string Name, string Title, IReadOnlyList<Piece> Pieces);
