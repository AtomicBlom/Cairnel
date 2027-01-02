namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>That a group got further.</summary>
/// <param name="State">How far, in the words of whoever wrote it.</param>
/// <param name="By">What they are called, or null if it was a program.</param>
public sealed record Step(DateTime When, string State, string? By = null);
