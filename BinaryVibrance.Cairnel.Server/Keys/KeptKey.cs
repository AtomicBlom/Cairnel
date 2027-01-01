namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What the server remembers of a key that it made, which isn't the key.</summary>
/// <param name="Id">What to call it by to delete it.</param>
/// <param name="Note">Where it is used, as whoever asked for it put it.</param>
/// <param name="By">Who made it, by their number, or null if that was the owner's key.</param>
public sealed record KeptKey(int Id, KeyKind Kind, string Hash, DateTime Made, string? Note = null, long? By = null);
