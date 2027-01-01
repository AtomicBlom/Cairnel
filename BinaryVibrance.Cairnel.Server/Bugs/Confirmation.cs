namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>That somebody has looked at a bug report that isn't vouched for, and says that it is to be dealt with.</summary>
/// <param name="By">What they are called, or null if it was the owner's key.</param>
public sealed record Confirmation(DateTime When, string? By = null);
