using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using BinaryVibrance.Cairnel.Client.Storage;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>
/// Records how the game is played, if the player agrees. Nothing here waits for the server: what happened goes to the storage
/// every second or so, and as the session ends, and is sent from there.
/// </summary>
public sealed class SessionRecorder
{
	internal const string Lines = ".jsonl";
	internal const string Recording = ".recording";

	/// <summary>The server takes no line that is longer.</summary>
	private const int LongestLine = 16 << 10;

	private readonly IStorage _storage;
	private readonly Consent _consent;
	private readonly string _version;
	private readonly bool _isOurs;
	private readonly Lock _lock = new();
	private readonly ArrayBufferWriter<byte> _ready = new();
	private readonly ArrayBufferWriter<byte> _line = new();
	private readonly Utf8JsonWriter _writer;
	private IGrowing? _growing;
	private string? _session;

	/// <summary>What the session goes by that is being recorded, or null if none is.</summary>
	public string? Session
	{
		get
		{
			lock (_lock)
				return _session;
		}
	}

	internal SessionRecorder(IStorage storage, Consent consent, string version, bool isOurs)
	{
		(_storage, _consent, _version, _isOurs) = (storage, consent, version, isOurs);
		_writer = new Utf8JsonWriter(_line);
		consent.Withdrawn += ThrowAway;
	}

	/// <summary>Begin a session, in place of the one before. Without the player's yes, nothing happens, here or in what follows.</summary>
	/// <param name="traits">What is so as it begins, for each trait that the version has.</param>
	/// <returns>Whether it is being recorded.</returns>
	public bool Begin(IReadOnlyDictionary<string, FieldValue>? traits = null)
	{
		lock (_lock)
		{
			End();
			if (_consent is not { IsGiven: true, Copy: { } copy })
				return false;
			var session = Id.New();
			try
			{
				_growing = _storage.Begin(session + Lines);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				return false;
			}
			_session = session;
			return Add(writer =>
			{
				writer.WriteStartObject();
				writer.WriteString("session", session);
				writer.WriteString("copy", copy);
				writer.WriteString("version", _version);
				if (_isOurs)
					writer.WriteBoolean("ours", true);
				if (traits is not null)
					GameEvent.Write(writer, "traits", traits);
				writer.WriteEndObject();
			});
		}
	}

	/// <summary>Something happened.</summary>
	/// <returns>Whether it is being recorded, which it isn't if it is far too long.</returns>
	public bool Add(GameEvent happened)
	{
		lock (_lock)
			return _session is not null && Add(happened.Write);
	}

	/// <summary>Send a file of the game's own beside the session, such as a replay.</summary>
	/// <returns>What a field of an event says to name it, or null if it can't be kept.</returns>
	public string? AddRecording(ReadOnlySpan<byte> what)
	{
		if (Session is not { } session)
			return null;
		var hash = Convert.ToHexStringLower(SHA256.HashData(what));
		try
		{
			_storage.Write($"{session}-{hash}{Recording}", what);
			return hash;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>The session is over.</summary>
	public void End()
	{
		lock (_lock)
		{
			Flush();
			Close();
		}
	}

	/// <summary>Put what has happened in the storage.</summary>
	internal void Flush()
	{
		lock (_lock)
		{
			if (_growing is null || _ready.WrittenCount == 0)
				return;
			try
			{
				_growing.Add(_ready.WrittenSpan);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				// There is no room. What is there already can still be sent, and the game goes on
				Close();
			}
			_ready.ResetWrittenCount();
		}
	}

	internal bool IsRecording(string session) => Session == session;

	/// <summary>Let go of everything that hasn't been sent.</summary>
	internal void ThrowAway()
	{
		lock (_lock)
			Close();
		foreach (var name in _storage.All().Where(static name => name.EndsWith(Lines, StringComparison.Ordinal) || name.EndsWith(Recording, StringComparison.Ordinal)))
			_storage.Delete(name);
	}

	private void Close()
	{
		_growing?.Dispose();
		(_growing, _session) = (null, null);
		_ready.ResetWrittenCount();
	}

	private bool Add(Action<Utf8JsonWriter> write)
	{
		_line.ResetWrittenCount();
		_writer.Reset();
		write(_writer);
		_writer.Flush();
		if (_line.WrittenCount > LongestLine)
			return false;
		_ready.Write(_line.WrittenSpan);
		_ready.Write("\n"u8);
		return true;
	}
}
