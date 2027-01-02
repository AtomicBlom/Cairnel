namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What the server remembers of a key that it made, which isn't the key.</summary>
/// <param name="Id">What to call it by to delete it.</param>
/// <param name="Kind">What it was made for, or null if it was made with <paramref name="Scopes"/> of its own.</param>
/// <param name="Note">Where it is used, as whoever asked for it put it.</param>
/// <param name="By">Who made it, by their number, or null if that was the owner's key.</param>
/// <param name="Scopes">What it lets a program do, or null if <paramref name="Kind"/> says that.</param>
public sealed record KeptKey(int Id, string Hash, DateTime Made, KeyKind? Kind = null, string? Note = null, long? By = null, IReadOnlyList<Scope>? Scopes = null)
{
	/// <summary>What it lets a program do, however that was said.</summary>
	internal IReadOnlyList<Scope> All => Scopes ?? Kind?.Scopes ?? [];

	internal May May => All.May;
}
