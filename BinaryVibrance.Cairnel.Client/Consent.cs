using System.Text.Json;
using BinaryVibrance.Cairnel.Client.Storage;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>Whether the player agrees to how they play being recorded and sent. Until they say so, it isn't.</summary>
public sealed class Consent
{
	internal const string File = "consent.json";

	private readonly IStorage _storage;
	private readonly int _terms;
	private readonly Lock _lock = new();
	private Answer? _answer;

	/// <summary>What they said, or null if they haven't been asked about all that is recorded now.</summary>
	public bool? IsGiven => Answered is { } answer && (answer.Terms >= _terms || !answer.IsYes) ? answer.IsYes : null;

	/// <summary>Whether anything may have been sent that could be deleted.</summary>
	public bool HasSent => Copy is not null;

	/// <summary>What this copy of the game goes by, or null if it has never sent anything.</summary>
	internal string? Copy => Answered?.Copy;

	/// <summary>What the server has still to be told to delete.</summary>
	internal IReadOnlyList<string> ToDelete => Answered?.ToDelete ?? [];

	/// <summary>The player doesn't agree any more.</summary>
	internal event Action? Withdrawn;

	/// <summary>There is something to tell the server.</summary>
	internal event Action? Changed;

	private Answer? Answered
	{
		get
		{
			lock (_lock)
				return _answer;
		}
	}

	internal Consent(IStorage storage, int terms)
	{
		(_storage, _terms) = (storage, terms);
		try
		{
			_answer = storage.Read(File) is { Length: > 0 } kept ? JsonSerializer.Deserialize(kept, ClientJson.Default.Answer) : null;
		}
		catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
		{
			// Then they are asked again
		}
	}

	/// <summary>The player has been asked, and this is what they said. What hasn't been sent goes nowhere after a no.</summary>
	public void Answer(bool isYes)
	{
		Change(answer => new Answer(isYes, _terms, isYes ? answer.Copy ?? Id.New() : answer.Copy, answer.ToDelete));
		if (!isYes)
			Withdrawn?.Invoke();
		Changed?.Invoke();
	}

	/// <summary>Have all that was sent be deleted, as soon as the server can be told. It is a no as well. If they agree again, it is as another copy of the game.</summary>
	public void DeleteEverything()
	{
		Change(answer => new Answer(false, _terms, null, answer.Copy is { } copy ? [.. answer.ToDelete, copy] : answer.ToDelete));
		Withdrawn?.Invoke();
		Changed?.Invoke();
	}

	/// <summary>The server has been told.</summary>
	internal void Deleted(string copy) => Change(answer => answer with { ToDelete = [.. answer.ToDelete.Where(other => other != copy)] });

	private void Change(Func<Answer, Answer> change)
	{
		lock (_lock)
		{
			_answer = change(_answer ?? new Answer(false, 0, null, []));
			try
			{
				_storage.Write(File, JsonSerializer.SerializeToUtf8Bytes(_answer, ClientJson.Default.Answer));
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				// It holds for as long as the game is open, and they are asked again the next time
			}
		}
	}
}
