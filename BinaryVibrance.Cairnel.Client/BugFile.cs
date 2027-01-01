namespace BinaryVibrance.Cairnel.Client;

/// <summary>A file that goes with a bug report, such as a picture.</summary>
/// <param name="Name">What to call it, such as <c>screen.png</c>.</param>
public sealed record BugFile(string Name, ReadOnlyMemory<byte> What);
