namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>A version that the server has.</summary>
/// <param name="Came">When it was uploaded.</param>
public sealed record KeptVersion(string Name, DateTime Came);
