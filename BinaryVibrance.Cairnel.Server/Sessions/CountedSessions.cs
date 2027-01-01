using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server.Sessions;

/// <summary>
/// Everything that was played, for whoever counts it, as lines of JSON. Each session begins with a <see cref="Heading"/>, and then has those of its
/// lines that fit the version that it was played on. Before the first session of a version is a line on how that compares with the version that all
/// of it is held against.
/// </summary>
internal static class CountedSessions
{
	/// <param name="against">The version that whoever asks goes by, or null if there is none.</param>
	public static async Task Write(SessionStore sessions, VersionStore versions, KnownVersion? against, Stream to, CancellationToken cancelled)
	{
		var known = new Dictionary<string, KnownVersion?>();
		foreach (var session in sessions.All())
		{
			// Somebody may just have had it deleted
			if (sessions.Read(session.Number) is not { } lines)
				continue;
			if (!known.TryGetValue(session.Version, out var version))
			{
				known[session.Version] = version = versions.Find(session.Version);
				await Say(new Comparison(session.Version, version is not null, version is null ? [] : against?.NotIn(version).Select(static thing => $"{thing.Kind}/{thing.Name}") ?? [], version is null ? [] : against?.MeantOtherwiseIn(version) ?? []));
			}
			var aside = version is null ? [] : SessionCheck.Of(version, lines).Select(static line => line.Line).ToHashSet();
			await Say(HeadingOf(session, lines.AsMemory(0, Array.IndexOf(lines, (byte)'\n')), version is not null && !aside.Contains(1), aside.Count));
			if (version is not null)
				await Fitting(lines, aside, to, cancelled);
		}

		async Task Say<T>(T what)
		{
			await JsonSerializer.SerializeAsync(to, what, FormatJson.Options, cancelled);
			await to.WriteAsync("\n"u8.ToArray(), cancelled);
		}
	}

	private static async Task Fitting(ReadOnlyMemory<byte> lines, HashSet<int> aside, Stream to, CancellationToken cancelled)
	{
		for (var number = 1; !lines.IsEmpty; number++)
		{
			var end = lines.Span.IndexOf((byte)'\n') + 1;
			if (number > 1 && !aside.Contains(number))
				await to.WriteAsync(lines[..end], cancelled);
			lines = lines[end..];
		}
	}

	private static Heading HeadingOf(KeptSession session, ReadOnlyMemory<byte> first, bool isFitting, int aside)
	{
		using var line = JsonDocument.Parse(first);
		return new Heading(session.Number, session.Session, PlayerOf(session.Copy), session.Version, session.Last, aside,
			session.Sender is null or { IsTrusted: true } && line.RootElement.TryGetProperty("ours", out var ours) && ours.ValueKind == JsonValueKind.True,
			isFitting && line.RootElement.TryGetProperty("traits", out var traits) ? traits.Clone() : null);
	}

	/// <summary>Tells one copy of the game from another. What the copy itself goes by lets whoever knows it delete what was played on it.</summary>
	private static string PlayerOf(string copy) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(copy)).AsSpan(0, 8));

	/// <param name="IsKnown">Whether it is here. None of what was played on it can be counted if it isn't.</param>
	/// <param name="Lacks">The things that it hasn't got, or has as something else, as <c>kind/name</c>.</param>
	/// <param name="Otherwise">The events that meant something else in it.</param>
	private sealed record Comparison(string Version, bool IsKnown, IEnumerable<string> Lacks, IEnumerable<string> Otherwise);

	/// <param name="Session">Its number here.</param>
	/// <param name="Id">What the game calls it, as a bug report that was made in it does.</param>
	/// <param name="Player">The same for all that was played on the same copy of the game.</param>
	/// <param name="Aside">How many of its lines don't fit its version.</param>
	/// <param name="IsOurs">Whether the game says that whoever makes it played, and the key that it came with bears that out.</param>
	/// <param name="Traits">What was so as it began.</param>
	private sealed record Heading(int Session, string Id, string Player, string Version, DateTime Last, int Aside, bool IsOurs, JsonElement? Traits);
}
