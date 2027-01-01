namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>A map of a version.</summary>
/// <param name="File">The hash of the file that it is in: see <see cref="Map"/>.</param>
public sealed record MapFile(string Name, string Title, string File);
