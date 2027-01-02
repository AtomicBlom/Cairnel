namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>That whoever builds a piece of work has read something.</summary>
/// <param name="Id">What they read, as <see cref="Told"/> has it, or nothing if they looked and there was nothing new.</param>
/// <param name="By">Who that was, as they call themselves.</param>
public sealed record Glance(string Id, string Piece, DateTime When, string? By = null);
