namespace BinaryVibrance.Cairnel.Client;

/// <summary>Where something happened.</summary>
/// <param name="Piece">The piece of the map that it was in, such as a room.</param>
/// <param name="X">Where in that piece.</param>
public readonly record struct Place(string Piece, double? X = null, double? Y = null, double? Z = null);
