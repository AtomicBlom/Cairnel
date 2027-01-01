using System.Security.Cryptography;
using System.Text.Json;
using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Tools;

/// <summary>A version as it is uploaded, with its files. It has been looked at just as the server will.</summary>
public sealed class BuiltVersion
{
	public string Name { get; }

	public JsonElement Json { get; }

	/// <summary>Its files, each by the hash of what is in it.</summary>
	public IReadOnlyDictionary<string, byte[]> Files { get; }

	/// <summary>What is wrong with it. The server won't have it if anything is.</summary>
	public IReadOnlyList<string> Problems { get; }

	private readonly KnownVersion? _known;

	public BuiltVersion(string name, JsonElement json, IReadOnlyDictionary<string, byte[]> files)
	{
		(Name, Json, Files) = (name, json, files);
		var reader = new VersionReader(hash => files.TryGetValue(hash, out var file) ? new MemoryStream(file, writable: false) : null);
		_known = reader.Read(json);
		Problems = Names.IsVersion(name) ? reader.Problems : ["A version's name is made of a to z, 0 to 9, dots, hyphens and underscores, begins with a letter or a number, and is at most 80 long.", .. reader.Problems];
	}

	/// <summary>Hold a session against it, as a game's own tests can.</summary>
	/// <param name="lines">The lines of a session, just as the game sends them.</param>
	/// <returns>The lines that don't fit, each with a reason.</returns>
	public IReadOnlyList<Aside> Check(ReadOnlyMemory<byte> lines) => SessionCheck.Of(_known ?? throw new InvalidOperationException(string.Join(" ", Problems)), lines);

	internal static string HashOf(byte[] file) => Convert.ToHexStringLower(SHA256.HashData(file));
}
