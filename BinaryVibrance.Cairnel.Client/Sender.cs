using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using BinaryVibrance.Cairnel.Client.Storage;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>Sends what is in the storage, and lets go of it once the server has it.</summary>
internal sealed class Sender : IDisposable
{
	/// <summary>How much of a session goes at once. The server takes no more than a little over this.</summary>
	private const int MostAtOnce = 200 << 10;

	/// <summary>In place of how much of a session was sent: the server won't have the rest.</summary>
	private const long Enough = long.MaxValue;

	private readonly HttpClient _http;
	private readonly IStorage _storage;
	private readonly Consent _consent;
	private readonly SessionRecorder _recorder;
	private readonly BugReports _bugs;
	private readonly Dictionary<string, long> _sent = [];
	// It may have them after an update, so the next run tries again
	private readonly HashSet<string> _refused = [];
	// Cancelled as the player says no, so that what is on its way goes nowhere either
	private CancellationTokenSource _agreed = new();

	public Sender(HttpClient http, IStorage storage, Consent consent, SessionRecorder recorder, BugReports bugs)
	{
		(_http, _storage, _consent, _recorder, _bugs) = (http, storage, consent, recorder, bugs);
		consent.Withdrawn += () => Interlocked.Exchange(ref _agreed, new CancellationTokenSource()).Cancel();
	}

	/// <summary>Send whatever there is.</summary>
	/// <returns>Whether the server took it all, or said for good that it won't.</returns>
	public async Task<bool> Send(CancellationToken cancelled)
	{
		try
		{
			// Something may have been in use as the player said no, and would go if they said yes again
			if (_consent.IsGiven is false)
				_recorder.ThrowAway();
			foreach (var copy in _consent.ToDelete)
			{
				using var answer = await _http.PostAsync("sessions/forget", new StringContent(copy), cancelled);
				if (answer.StatusCode != HttpStatusCode.NoContent)
					throw NotNow(answer);
				_consent.Deleted(copy);
			}
			foreach (var name in _storage.All().Where(name => name.EndsWith(BugReports.Ending, StringComparison.Ordinal) && !_refused.Contains(name)))
				await SendBug(name, cancelled);
			// Taken before it is looked at whether they agree, so that a no is never missed
			using var agreed = CancellationTokenSource.CreateLinkedTokenSource(Volatile.Read(ref _agreed).Token, cancelled);
			foreach (var name in _storage.All().Where(static name => name.EndsWith(SessionRecorder.Lines, StringComparison.Ordinal)))
				await SendSession(name, agreed.Token);
			foreach (var name in _storage.All().Where(static name => name.EndsWith(SessionRecorder.Recording, StringComparison.Ordinal)))
				await SendRecording(name, agreed.Token);
			return true;
		}
		catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
		{
			return false;
		}
	}

	public void Dispose() => _http.Dispose();

	private async Task SendBug(string name, CancellationToken cancelled)
	{
		var bug = name[..^BugReports.Ending.Length];
		try
		{
			var form = new ByteArrayContent(_storage.Read(name)) { Headers = { ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={BugReports.BoundaryOf(bug)}") } };
			using var answer = await _http.PostAsync("bugs", form, cancelled);
			if (IsNever(answer.StatusCode))
			{
				_refused.Add(name);
				_bugs.Say(bug, BugState.Refused);
				return;
			}
			var number = await NumberIn(answer, cancelled);
			_storage.Delete(name);
			_bugs.Say(bug, BugState.Sent, $"{number}");
		}
		catch
		{
			_bugs.Say(bug, BugState.Waiting);
			throw;
		}
	}

	private async Task SendSession(string name, CancellationToken cancelled)
	{
		var session = name[..^SessionRecorder.Lines.Length];
		while (_consent.IsGiven is true)
		{
			// Asked before it is read, as what is read after it is over is all that there will ever be
			var isOver = !_recorder.IsRecording(session);
			var sent = _sent.GetValueOrDefault(session);
			var lines = sent == Enough ? [] : _storage.Read(name, sent, MostAtOnce);
			// The last line may be half there
			var length = lines.AsSpan().LastIndexOf((byte)'\n') + 1;
			if (length == 0)
			{
				if (isOver && _storage.Delete(name))
					_sent.Remove(session);
				return;
			}
			using var answer = await _http.PostAsync($"sessions/{session}?from={sent}", new ByteArrayContent(lines, 0, length), cancelled);
			if (IsNever(answer.StatusCode))
			{
				_sent[session] = Enough;
				continue;
			}
			// Where it goes on from, which an earlier run may have got to already
			var there = await NumberIn(answer, cancelled);
			if (there == sent)
				throw NotNow(answer);
			_sent[session] = there;
		}
	}

	private async Task SendRecording(string name, CancellationToken cancelled)
	{
		if (_consent.IsGiven is not true || name[..^SessionRecorder.Recording.Length].Split('-') is not [var session, var hash])
			return;
		using var answer = await _http.PutAsync($"sessions/{session}/recordings/{hash}", new ByteArrayContent(_storage.Read(name)), cancelled);
		// The session may not have begun there yet. If it isn't here either, somebody had it deleted. It is here from the start, though nothing may be in it yet
		if (answer.StatusCode == HttpStatusCode.Conflict ? !_storage.All().Contains(session + SessionRecorder.Lines) : IsNever(answer.StatusCode))
			_storage.Delete(name);
		else if (answer.StatusCode == HttpStatusCode.OK && (await answer.Content.ReadAsStringAsync(cancelled)).Trim() == hash)
			_storage.Delete(name);
		else if (answer.StatusCode != HttpStatusCode.Conflict)
			throw NotNow(answer);
	}

	/// <summary>The number in an answer. Something else may answer for the server, such as a hotel's network that wants a name first, and doesn't say one.</summary>
	private static async Task<long> NumberIn(HttpResponseMessage answer, CancellationToken cancelled) =>
		answer.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created or HttpStatusCode.Conflict
			&& long.TryParse(await answer.Content.ReadAsStringAsync(cancelled), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : throw NotNow(answer);

	/// <summary>Whether the answer would be the same another time. Anything else may be put right, a wrong key and a full disk included.</summary>
	private static bool IsNever(HttpStatusCode status) => status is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge;

	private static HttpRequestException NotNow(HttpResponseMessage answer) => new("The server didn't take it.", null, answer.StatusCode);
}
