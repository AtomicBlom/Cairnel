using System.Buffers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Client.Storage;

namespace BinaryVibrance.Cairnel.Client;

/// <summary>
/// Sends bug reports. Whoever makes one means it to be sent, so that doesn't depend on whether they agreed to how they play being
/// recorded. If they didn't, nothing in it says whose it is.
/// </summary>
public sealed class BugReports
{
	internal const string Ending = ".bug";

	// The server takes no more than this
	private const int LongestText = 10_000;
	private const int LongestAbout = 2_000;

	private readonly IStorage _storage;
	private readonly SessionRecorder _recorder;
	private readonly string _version;
	private readonly ConcurrentDictionary<string, BugDelivery> _deliveries = [];

	/// <summary>There is one to send.</summary>
	internal event Action? Made;

	internal BugReports(IStorage storage, SessionRecorder recorder, string version) => (_storage, _recorder, _version) = (storage, recorder, version);

	/// <summary>Send a bug report. It is in the storage by the time that this is over.</summary>
	/// <param name="text">What the player wrote.</param>
	/// <param name="about">Whatever else helps, such as where they were.</param>
	/// <param name="files">At most eight, and 80 MB in all.</param>
	public BugDelivery Send(string text, IReadOnlyDictionary<string, string>? about = null, params IReadOnlyList<BugFile> files) => Send(text, about, files, isCrash: false);

	/// <summary>Say that the game is crashing. It is sent the next time that it is open.</summary>
	/// <param name="what">What went wrong, such as the exception.</param>
	public BugDelivery Crashed(string what, IReadOnlyDictionary<string, string>? about = null, params IReadOnlyList<BugFile> files) => Send(what, about, files, isCrash: true);

	internal static string BoundaryOf(string bug) => $"cairnel-{bug}";

	/// <summary>Say what became of one, if anybody in this run of the game wants to know.</summary>
	internal void Say(string bug, BugState state, string? number = null) => _deliveries.GetValueOrDefault(bug)?.Say(state, number);

	private BugDelivery Send(string text, IReadOnlyDictionary<string, string>? about, IReadOnlyList<BugFile> files, bool isCrash)
	{
		var delivery = new BugDelivery();
		_deliveries[delivery.Id] = delivery;
		try
		{
			_storage.Write(delivery.Id + Ending, Form(delivery.Id, Said(delivery.Id, text, about, isCrash), files));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			delivery.Say(BugState.Lost);
			return delivery;
		}
		Made?.Invoke();
		return delivery;
	}

	private ReadOnlySpan<byte> Said(string bug, string text, IReadOnlyDictionary<string, string>? about, bool isCrash)
	{
		var said = new ArrayBufferWriter<byte>();
		using var writer = new Utf8JsonWriter(said);
		writer.WriteStartObject();
		writer.WriteString("id", bug);
		writer.WriteString("version", _version);
		writer.WriteString("made", DateTimeOffset.UtcNow);
		writer.WriteString("text", Cut(text, LongestText));
		if (_recorder.Session is { } session)
			writer.WriteString("session", session);
		if (isCrash)
			writer.WriteBoolean("isCrash", true);
		writer.WriteStartObject("about");
		foreach (var (name, value) in about ?? new Dictionary<string, string>())
			writer.WriteString(name, Cut(value, LongestAbout));
		writer.WriteEndObject();
		writer.WriteEndObject();
		writer.Flush();
		return said.WrittenSpan;
	}

	/// <summary>The whole of what is sent, as it is sent, so that it is the same however often that takes.</summary>
	private static ReadOnlySpan<byte> Form(string bug, ReadOnlySpan<byte> said, IReadOnlyList<BugFile> files)
	{
		var form = new ArrayBufferWriter<byte>(said.Length + files.Sum(static file => file.What.Length) + 1024);
		Begin("name=\"bug\"", "application/json");
		form.Write(said);
		foreach (var file in files)
		{
			Begin($"name=\"file\"; filename=\"{string.Concat(file.Name.Where(static letter => char.IsAsciiLetterOrDigit(letter) || letter is '.' or '-' or '_'))}\"", "application/octet-stream");
			form.Write(file.What.Span);
		}
		Write($"\r\n--{BoundaryOf(bug)}--\r\n");
		return form.WrittenSpan;

		void Begin(string what, string type) => Write($"\r\n--{BoundaryOf(bug)}\r\nContent-Disposition: form-data; {what}\r\nContent-Type: {type}\r\n\r\n");

		void Write(string text) => Encoding.UTF8.GetBytes(text, form);
	}

	private static string Cut(string text, int most) => text.Length <= most ? text : text[..most];
}
