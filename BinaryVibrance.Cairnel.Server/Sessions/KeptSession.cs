using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>A session that the server has, or has the beginning of.</summary>
/// <param name="Number">What everybody here calls it.</param>
/// <param name="Session">What the game calls it, which a bug report that was made in it says too.</param>
/// <param name="Copy">The copy of the game that it was played on.</param>
/// <param name="Version">The version that it was played on, which needn't be here yet.</param>
/// <param name="Length">How many bytes there are of it.</param>
/// <param name="Last">When the last of them came.</param>
/// <param name="Sender">Which key it began with, or null if it came before that was written down.</param>
public sealed record KeptSession(int Number, string Session, string Copy, string Version, long Length, DateTime Last, Sender? Sender = null);
