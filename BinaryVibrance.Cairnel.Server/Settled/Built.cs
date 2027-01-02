namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>That what was decided is so in the game now.</summary>
/// <param name="By">What whoever says so is called, or null if it is a program.</param>
/// <param name="How">What made it so, such as the commit, or why there was nothing to build.</param>
public sealed record Built(DateTime When, string How, string? By = null);
