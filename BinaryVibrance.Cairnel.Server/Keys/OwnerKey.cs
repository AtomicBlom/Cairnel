using System.Security.Cryptography;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>The key of whoever runs the server, which is made the first time that it runs, and kept in a file.</summary>
public sealed class OwnerKey
{
	private readonly byte[] _expected;

	private OwnerKey(string key) => _expected = Secret.HashOf(key);

	public static OwnerKey In(string path)
	{
		if (File.Exists(path) && File.ReadAllText(path).Trim() is { Length: > 0 } kept)
			return new OwnerKey(kept);
		var made = Secret.Make("owner");
		// Nobody else on the computer may read it, from the moment that it is there
		var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
		if (!OperatingSystem.IsWindows())
			options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
		using var file = new StreamWriter(path, options);
		file.Write(made + "\n");
		return new OwnerKey(made);
	}

	internal bool Is(byte[] hash) => CryptographicOperations.FixedTimeEquals(hash, _expected);
}
