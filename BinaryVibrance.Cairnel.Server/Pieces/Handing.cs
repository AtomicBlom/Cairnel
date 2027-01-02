using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Logs;

namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>What came of asking for a piece of work.</summary>
/// <param name="Group">It, which is now theirs who asked, or null if there is none for them.</param>
/// <param name="Told">What there is in the log that they have to know.</param>
/// <param name="Waits">What keeps anybody from beginning on the one that they asked for.</param>
/// <param name="Problem">Why they can't have it, if it waits for nothing.</param>
internal readonly record struct Handing(SharedGroup? Group = null, IReadOnlyList<Told>? Told = null, IReadOnlyList<Wait>? Waits = null, string? Problem = null);
