using BinaryVibrance.Cairnel.Client.Storage;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>
/// What a game has of Cairnel: one of these, for as long as it is open. Nothing that is asked of it waits for the server or throws
/// because of one, so it can be called from wherever the game runs.
/// </summary>
public sealed class CairnelClient : IDisposable, IAsyncDisposable
{
	/// <summary>How many times in a row it is left out at the most, if the server can't be reached.</summary>
	private const int LongestPatience = 64;

	private readonly CairnelOptions _options;
	private readonly Sender _sender;
	private readonly SemaphoreSlim _wanted = new(0);
	private readonly CancellationTokenSource _closed = new();
	private readonly CancellationTokenSource _giveUp = new();
	private readonly Task _keeping;
	private readonly Task _sending;

	/// <summary>Whether the player agrees to how they play being recorded.</summary>
	public Consent Consent { get; }

	/// <summary>How they play.</summary>
	public SessionRecorder Session { get; }

	public BugReports Bugs { get; }

	/// <param name="version">What this version of the game is called on the server.</param>
	/// <exception cref="ArgumentException">No version can be called that.</exception>
	public CairnelClient(GameServer server, IStorage storage, string version, CairnelOptions? options = null)
	{
		if (version is not { Length: > 0 and <= 80 } || version.Any(static letter => !char.IsAsciiLetterLower(letter) && !char.IsAsciiDigit(letter) && letter is not ('.' or '-' or '_')) || !char.IsAsciiLetterOrDigit(version[0]))
			throw new ArgumentException("A version's name is made of a to z, 0 to 9, dots, hyphens and underscores, begins with a letter or a number, and is at most 80 long.", nameof(version));
		_options = options ?? new CairnelOptions();
		Consent = new Consent(storage, _options.Terms);
		Session = new SessionRecorder(storage, Consent, version, _options.IsOurs);
		Bugs = new BugReports(storage, Session, version);
		_sender = new Sender(server.Connect(), storage, Consent, Session, Bugs);
		Consent.Changed += SendNow;
		Bugs.Made += SendNow;
		_keeping = Task.Run(KeepKeeping);
		_sending = Task.Run(KeepSending);
	}

	/// <summary>Close it with the game. What happened is in the storage before anything else, and then it has a moment to be sent.</summary>
	public void Dispose()
	{
		if (!Close())
			return;
		// A browser has only the one thread, and it can't wait for itself
		if (OperatingSystem.IsBrowser())
			_giveUp.CancelAfter(_options.LastWords);
		else if (!_sending.Wait(_options.LastWords))
			_giveUp.Cancel();
	}

	/// <inheritdoc cref="Dispose"/>
	public async ValueTask DisposeAsync()
	{
		if (Close())
			await Task.WhenAny(_sending, Task.Delay(_options.LastWords));
		await _giveUp.CancelAsync();
	}

	/// <returns>Whether it was open.</returns>
	private bool Close()
	{
		Session.End();
		if (_closed.IsCancellationRequested)
			return false;
		_closed.Cancel();
		return true;
	}

	private void SendNow() => _wanted.Release();

	private async Task KeepKeeping()
	{
		using var timer = new PeriodicTimer(_options.Keep);
		try
		{
			while (await timer.WaitForNextTickAsync(_closed.Token))
				Session.Flush();
		}
		catch (OperationCanceledException)
		{
			// The game is over, and the session with it
		}
	}

	private async Task KeepSending()
	{
		var (patience, waited, isWanted) = (0, 0, true);
		while (!_closed.IsCancellationRequested)
		{
			// The longer that it hasn't worked, the seldomer it is tried, unless there is something new
			if (isWanted || waited++ >= patience)
				(patience, waited) = (await _sender.Send(_giveUp.Token) ? 0 : Math.Min(patience * 2 + 1, LongestPatience), 0);
			try
			{
				isWanted = await _wanted.WaitAsync(_options.Send, _closed.Token);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
		// Nobody has to wait for a server that wasn't there a moment ago
		if (patience == 0)
			await _sender.Send(_giveUp.Token);
		_sender.Dispose();
	}
}
