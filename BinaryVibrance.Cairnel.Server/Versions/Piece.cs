using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>
/// A part of a map that stays as it is when the map around it changes, such as a room. Places are given as a piece and a
/// position in it, so that they go with it if it is moved.
/// </summary>
/// <param name="Name">What events call it. No other piece of the version has the same.</param>
/// <param name="X">Where it is on the map, in whatever the game measures in.</param>
/// <param name="Level">Which floor it is on.</param>
/// <param name="Group">What it is a part of, such as an area.</param>
/// <param name="Draw">What it looks like. Nothing reads that yet.</param>
public sealed record Piece(string Name, double X, double Y, double Width, double Height, string? Title = null, string? Group = null, int Level = 0, JsonElement? Draw = null);
