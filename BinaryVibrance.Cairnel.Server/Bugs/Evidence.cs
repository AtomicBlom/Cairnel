namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What somebody found when they tried a bug report, for whoever decides what becomes of it.</summary>
/// <param name="When">When it got here.</param>
/// <param name="Files">What they saw, such as pictures.</param>
/// <param name="By">What they are called, or null if it was a program.</param>
public sealed record Evidence(DateTime When, Finding Finding, IReadOnlyList<BugFile> Files, string? By = null);
