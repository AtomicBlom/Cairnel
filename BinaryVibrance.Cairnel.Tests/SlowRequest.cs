using System.Net.Sockets;
using System.Text;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>A request that stops after it has begun to send something, for as long as a test likes.</summary>
internal sealed class SlowRequest : IDisposable
{
	private readonly TcpClient _line = new();
	private readonly byte[] _rest;

	private SlowRequest(byte[] rest) => _rest = rest;

	/// <param name="who">The headers that say who it is, each on a line.</param>
	public static async Task<SlowRequest> Begin(Running running, string method, string path, string who, HttpContent what)
	{
		var body = await what.ReadAsByteArrayAsync();
		var request = new SlowRequest(body[5..]);
		await request._line.ConnectAsync(running.Address.Host, running.Address.Port);
		var heading = $"{method} {path} HTTP/1.1\r\nHost: {running.Address.Authority}\r\n{who}\r\nContent-Type: {what.Headers.ContentType}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
		await request._line.GetStream().WriteAsync((byte[])[.. Encoding.ASCII.GetBytes(heading), .. body[..5]]);
		return request;
	}

	/// <summary>Send the rest.</summary>
	/// <returns>The whole answer.</returns>
	public async Task<string> Finish()
	{
		await _line.GetStream().WriteAsync(_rest);
		return await Answer();
	}

	/// <summary>Wait for the server to say something, or to hang up, which is an empty answer.</summary>
	public async Task<string> Answer()
	{
		try
		{
			return await new StreamReader(_line.GetStream()).ReadToEndAsync();
		}
		catch (IOException)
		{
			return "";
		}
	}

	public void Dispose() => _line.Dispose();
}
