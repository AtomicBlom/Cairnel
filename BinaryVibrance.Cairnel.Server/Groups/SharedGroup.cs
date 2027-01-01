namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>Bug reports that are fixed together, and all that is known about them, as whoever sorted them wrote it.</summary>
/// <param name="Version">Changes each time that the text does, and is never the same again.</param>
public sealed record SharedGroup(string Name, int Version, string Text);
