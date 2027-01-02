using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Tells whoever is listening of each bug report, each group and each question as it comes or is changed.</summary>
public sealed class News(CancellationToken closing)
{
	/// <summary>A bug report has come, or there is something new about it. What follows is its number.</summary>
	public const string Bug = "bug";

	/// <summary>A group of them has changed, or is gone. What follows is its name.</summary>
	public const string Group = "group";

	/// <summary>A question has changed, or is gone, and with it what is settled if somebody has just decided. What follows is its number.</summary>
	public const string Question = "question";

	/// <summary>Something about what is settled has changed that no question was asked about: that it is built, or still holds. Nothing follows.</summary>
	public const string Settled = "settled";

	/// <summary>A plan has changed, or is gone. What follows is its name. What its parts say is changed by a question.</summary>
	public const string Plan = "plan";

	/// <summary>Somebody has written something in the log or read it, or has said what a computer has. Nothing follows.</summary>
	public const string Log = "log";

	/// <summary>Nothing has, but the line is open. It is the first thing said, and everything after it is heard.</summary>
	public const string Listening = "listening";

	// Often enough that nothing in between takes the line for dead, and that a listener soon knows if it is
	private static readonly TimeSpan Silence = TimeSpan.FromSeconds(20);

	private readonly ConcurrentDictionary<Channel<SseItem<string>>, bool> _listeners = [];

	public void TellOfBug(int number) => Tell(new SseItem<string>($"{number}", Bug));

	public void TellOfGroup(string name) => Tell(new SseItem<string>(name, Group));

	public void TellOfQuestion(int number) => Tell(new SseItem<string>($"{number}", Question));

	public void TellOfPlan(string name) => Tell(new SseItem<string>(name, Plan));

	public void TellOfSettled() => Tell(new SseItem<string>("", Settled));

	public void TellOfLog() => Tell(new SseItem<string>("", Log));

	private void Tell(SseItem<string> item)
	{
		foreach (var listener in _listeners.Keys)
			listener.Writer.TryWrite(item);
	}

	/// <param name="isWelcome">Whether whoever listens still may.</param>
	public async IAsyncEnumerable<SseItem<string>> Listen(Func<bool> isWelcome, [EnumeratorCancellation] CancellationToken gone)
	{
		using var over = CancellationTokenSource.CreateLinkedTokenSource(gone, closing);
		// Somebody who has stopped reading doesn't fill the memory: they look at all there is when they are back
		var heard = Channel.CreateBounded<SseItem<string>>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest });
		_listeners[heard] = true;
		try
		{
			yield return new SseItem<string>("", Listening);
			while (!over.IsCancellationRequested)
			{
				var news = await Next(heard.Reader, over.Token);
				if (over.IsCancellationRequested || !isWelcome())
					yield break;
				yield return news;
			}
		}
		finally
		{
			_listeners.TryRemove(heard, out _);
		}
	}

	private static async Task<SseItem<string>> Next(ChannelReader<SseItem<string>> heard, CancellationToken over)
	{
		using var patience = CancellationTokenSource.CreateLinkedTokenSource(over);
		patience.CancelAfter(Silence);
		try
		{
			return await heard.ReadAsync(patience.Token);
		}
		catch (OperationCanceledException)
		{
			return new SseItem<string>("", Listening);
		}
	}
}
