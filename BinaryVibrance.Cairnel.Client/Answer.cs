namespace BinaryVibrance.Cairnel.Client;

/// <summary>What a player has said, as it is kept.</summary>
/// <param name="Terms">What they were told of when they said it.</param>
/// <param name="Copy">What this copy of the game goes by.</param>
/// <param name="ToDelete">What it went by before, if the server has still to be told to delete that.</param>
internal sealed record Answer(bool IsYes, int Terms, string? Copy, string[] ToDelete);
