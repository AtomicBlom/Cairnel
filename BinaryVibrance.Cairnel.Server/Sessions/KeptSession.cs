using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>A session that the server has, or has the beginning of.</summary>
/// <param name="Number">What everybody here calls it.</param>
/// <param name="Session">What the game calls it, which a bug report that was made in it says too.</param>
/// <param name="Copy">The copy of the game that it was played on. Nobody is told, as whoever knows it can have all that was played on it deleted.</param>
/// <param name="Version">The version that it was played on, which needn't be here yet.</param>
/// <param name="Length">How many bytes there are of it.</param>
/// <param name="Last">When the last of them came.</param>
/// <param name="Sender">Which key it began with, or null if it came before that was written down.</param>
public sealed record KeptSession(int Number, string Session, [property: JsonIgnore] string Copy, string Version, long Length, DateTime Last, Sender? Sender = null)
{
	/// <summary>Tells one copy of the game from another, for whoever reads. It looks like what the copy goes by, and nobody can work that out from it.</summary>
	public string Player => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Copy)).AsSpan(0, 16));

	/// <summary>Whether somebody may add to it, or have it deleted by what its copy goes by. Nobody may to what whoever makes the game played, but they.</summary>
	public bool IsOpenTo(Sender sender) => sender.IsTrusted || Sender is not { IsTrusted: true };
}
