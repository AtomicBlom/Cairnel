namespace BinaryVibrance.Cairnel.Format;

/// <summary>What a piece of a map looks like, roughly. It is stretched over the piece, so a letter can stand for as much of it as the game likes.</summary>
/// <param name="Rows">
/// From the top down, all equally long: <c>#</c> is solid, a space is open, <c>^</c> hurts, and anything else is something small,
/// such as a platform or a door.
/// </param>
public sealed record Drawing(IReadOnlyList<string> Rows);
