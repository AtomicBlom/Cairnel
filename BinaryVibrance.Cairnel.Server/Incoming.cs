using System.Buffers;
using System.Security.Cryptography;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>A file that is being sent.</summary>
internal static class Incoming
{
	/// <summary>Write it to the disk, and work out the SHA-256 of what is in it on the way.</summary>
	/// <returns>That and how long it is, or null if it is more than it may be.</returns>
	public static async Task<(string Hash, long Length)?> Write(Stream sent, string path, long most, CancellationToken cancelled)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var buffer = ArrayPool<byte>.Shared.Rent(1 << 16);
		try
		{
			await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 0, useAsync: true);
			long length = 0;
			int read;
			while ((read = await sent.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancelled)) > 0)
			{
				if ((length += read) > most)
					return null;
				hash.AppendData(buffer, 0, read);
				await file.WriteAsync(buffer.AsMemory(0, read), cancelled);
			}
			// Whoever sent it is about to be told that it is safe here
			file.Flush(flushToDisk: true);
			return (Convert.ToHexStringLower(hash.GetHashAndReset()), length);
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}
	}
}
