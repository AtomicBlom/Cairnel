namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>A file that came with a bug report.</summary>
/// <param name="Name">What the game called it. It isn't called that on the disk.</param>
/// <param name="Hash">The SHA-256 of what is in it.</param>
public sealed record BugFile(string Name, string Hash, long Length);
