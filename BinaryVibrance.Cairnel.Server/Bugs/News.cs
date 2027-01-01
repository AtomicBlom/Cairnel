using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Tells whoever is listening of each bug report as there is something to do about it.</summary>
public sealed class News(CancellationToken closing)
{
	/// <summary>A bug report has come, or has been confirmed. What follows is its number.</summary>
	public const string Bug = "bug";

	/// <summary>Nothing has, but the line is open. It is the first thing said, and everything after it is heard.</summary>
	public const string Listening = "listening";

	// Often enough that nothing in between takes the line for dead, and that a listener soon knows if it is
	private static readonly TimeSpan Silence = TimeSpan.FromSeconds(20);

	private readonly ConcurrentDictionary<Channel<int>, bool> _listeners = [];

	public void Tell(int number)
	{
		foreach (var listener in _listeners.Keys)
			listener.Writer.TryWrite(number);
	}

	/// <param name="isWelcome">Whether whoever listens still may.</param>
	public async IAsyncEnumerable<SseItem<string>> Listen(Func<bool> isWelcome, [EnumeratorCancellation] CancellationToken gone)
	{
		using var over = CancellationTokenSource.CreateLinkedTokenSource(gone, closing);
		// Somebody who has stopped reading doesn't fill the memory: they look at all there is when they are back
		var heard = Channel.CreateBounded<int>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest });
		_listeners[heard] = true;
		try
		{
			yield return new SseItem<string>("", Listening);
			while (!over.IsCancellationRequested)
			{
				var number = await Next(heard.Reader, over.Token);
				if (over.IsCancellationRequested || !isWelcome())
					yield break;
				yield return number is { } came ? new SseItem<string>($"{came}", Bug) : new SseItem<string>("", Listening);
			}
		}
		finally
		{
			_listeners.TryRemove(heard, out _);
		}
	}

	private static async Task<int?> Next(ChannelReader<int> heard, CancellationToken over)
	{
		using var patience = CancellationTokenSource.CreateLinkedTokenSource(over);
		patience.CancelAfter(Silence);
		try
		{
			return await heard.ReadAsync(patience.Token);
		}
		catch (OperationCanceledException)
		{
			return null;
		}
	}
}
