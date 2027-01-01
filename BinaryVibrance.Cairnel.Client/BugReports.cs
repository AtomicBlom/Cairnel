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
	/// <param name="about">Whatever else helps.</param>
	/// <param name="place">Where they were.</param>
	/// <param name="time">How far into the session it was, in seconds, as events have it.</param>
	/// <param name="marks">What they drew over the first of the files, at most 50. What is written there needn't be in the text as well.</param>
	/// <param name="files">At most eight, and 80 MB in all.</param>
	public BugDelivery Send(string text, IReadOnlyDictionary<string, string>? about = null, Place? place = null, double? time = null, IReadOnlyList<Mark>? marks = null, params IReadOnlyList<BugFile> files) => Send(new Report(text, about, place, time) { Marks = marks ?? [] }, files);

	/// <summary>Say that the game is crashing. It is sent the next time that it is open.</summary>
	/// <param name="what">What went wrong, such as the exception.</param>
	public BugDelivery Crashed(string what, IReadOnlyDictionary<string, string>? about = null, Place? place = null, double? time = null, params IReadOnlyList<BugFile> files) => Send(new Report(what, about, place, time) { IsCrash = true }, files);

	/// <summary>Send one that was made before this, such as when the game didn't know of a server yet.</summary>
	/// <param name="version">The version of the game that it was made on.</param>
	/// <param name="made">When it was made.</param>
	/// <exception cref="ArgumentException">No version can be called that.</exception>
	public BugDelivery SendEarlier(string version, DateTimeOffset made, string text, IReadOnlyDictionary<string, string>? about = null, Place? place = null, IReadOnlyList<Mark>? marks = null, params IReadOnlyList<BugFile> files) => VersionName.IsOne(version) ? Send(new Report(text, about, place, Time: null) { Marks = marks ?? [], Earlier = (version, made) }, files) : throw new ArgumentException(VersionName.Rule, nameof(version));

	internal static string BoundaryOf(string bug) => $"cairnel-{bug}";

	/// <summary>Say what became of one, if anybody in this run of the game wants to know.</summary>
	internal void Say(string bug, BugState state, string? number = null) => _deliveries.GetValueOrDefault(bug)?.Say(state, number);

	private BugDelivery Send(Report report, IReadOnlyList<BugFile> files)
	{
		var delivery = new BugDelivery();
		_deliveries[delivery.Id] = delivery;
		try
		{
			_storage.Write(delivery.Id + Ending, Form(delivery.Id, Said(delivery.Id, report), files));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			delivery.Say(BugState.Lost);
			return delivery;
		}
		Made?.Invoke();
		return delivery;
	}

	private ReadOnlySpan<byte> Said(string bug, Report report)
	{
		var said = new ArrayBufferWriter<byte>();
		using var writer = new Utf8JsonWriter(said);
		writer.WriteStartObject();
		writer.WriteString("id", bug);
		writer.WriteString("version", report.Earlier?.Version ?? _version);
		writer.WriteString("made", report.Earlier?.Made ?? DateTimeOffset.UtcNow);
		writer.WriteString("text", Cut(report.Text, LongestText));
		if (report.Earlier is null && _recorder.Session is { } session)
		{
			writer.WriteString("session", session);
			GameEvent.Write(writer, "time", report.Time);
		}
		if (report.Place is { } place)
			place.Write(writer);
		if (report.IsCrash)
			writer.WriteBoolean("isCrash", true);
		if (report.Marks.Count > 0)
		{
			writer.WriteStartArray("marks");
			foreach (var mark in report.Marks.Take(Mark.Most))
				mark.Write(writer);
			writer.WriteEndArray();
		}
		writer.WriteStartObject("about");
		foreach (var (name, value) in report.About ?? new Dictionary<string, string>())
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

	/// <param name="Time">How far into the session, which says nothing without one.</param>
	private sealed record Report(string Text, IReadOnlyDictionary<string, string>? About, Place? Place, double? Time)
	{
		public bool IsCrash { get; init; }

		public IReadOnlyList<Mark> Marks { get; init; } = [];

		/// <summary>The version that it was made on and when, if that was before this.</summary>
		public (string Version, DateTimeOffset Made)? Earlier { get; init; }
	}
}
