namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>That a group got further.</summary>
/// <param name="State">How far, in the words of whoever wrote it.</param>
/// <param name="By">What they are called, or null if it was a program.</param>
/// <param name="Why">Why it was sent back, or what became of it, if it says so.</param>
public sealed record Step(DateTime When, string State, string? By = null, string? Why = null);
