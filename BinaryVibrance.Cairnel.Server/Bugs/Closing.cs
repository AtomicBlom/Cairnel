namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>That a bug report, or a group of them, has been dealt with. It is still there for a while, for whoever wants to see what became of it.</summary>
/// <param name="By">What whoever closed it is called, or null if it was a program.</param>
/// <param name="Why">What became of it.</param>
public sealed record Closing(DateTime When, string? By = null, string? Why = null);
