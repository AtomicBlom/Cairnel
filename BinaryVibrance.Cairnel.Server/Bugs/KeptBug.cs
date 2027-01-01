namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>A bug report that the server has.</summary>
/// <param name="Number">What everybody calls it. No two of a game ever have the same.</param>
/// <param name="Came">When it got here.</param>
public sealed record KeptBug(int Number, DateTime Came, Bug Bug, IReadOnlyList<BugFile> Files);
