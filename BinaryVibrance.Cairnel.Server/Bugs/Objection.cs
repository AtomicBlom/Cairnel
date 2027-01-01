namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>That somebody has looked at what was done about a bug report, and that it isn't right yet.</summary>
/// <param name="Text">What is still wrong.</param>
/// <param name="By">What they are called, or null if it was the owner's key.</param>
public sealed record Objection(DateTime When, string Text, string? By = null);
