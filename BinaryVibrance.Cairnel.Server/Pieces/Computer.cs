namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>A computer that pieces of work are built on.</summary>
/// <param name="Has">What it has that not every computer does, in words of whoever set it up.</param>
/// <param name="When">When it said so.</param>
public sealed record Computer(string Name, IReadOnlyList<string> Has, DateTime When);
