using System.Text.Json.Serialization;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What a game says in a bug report, beside the files that come with it.</summary>
/// <param name="Id">What the game made up to call it by, so that one that is sent twice is one.</param>
/// <param name="Made">When it was made.</param>
/// <param name="Text">What the player wrote, or what a crash said.</param>
/// <param name="Session">The session that it was made in, if that is being recorded.</param>
/// <param name="IsCrash">Whether the game sent it by itself, because it crashed.</param>
/// <param name="Time">How far into the session, in seconds.</param>
/// <param name="Piece">The piece of the map that the player was in, and <paramref name="X"/>, <paramref name="Y"/> and <paramref name="Z"/> where in it.</param>
/// <param name="About">Whatever else the game wants to say.</param>
/// <param name="Marks">What they drew over the first picture, and wrote there.</param>
/// <param name="As">What a program calls itself that found it. Nobody vouches for that.</param>
/// <param name="Kind">What a program says that it reports, which is a fault if it says nothing. Nobody vouches for that either.</param>
public sealed record Bug(
	string Id, string Version, DateTimeOffset Made, string Text = "", string? Session = null, bool IsCrash = false, double? Time = null, string? Piece = null, double? X = null, double? Y = null, double? Z = null,
	IReadOnlyDictionary<string, string>? About = null, IReadOnlyList<Mark>? Marks = null, string? As = null, ReportKind? Kind = null)
{
	private const int LongestText = 10_000;
	private const int LongestAbout = 2_000;
	private const int MostAbout = 50;
	private const int LongestPiece = 200;
	private const int MostMarks = 50;

	/// <summary>Whether a game would say that.</summary>
	[JsonIgnore]
	public bool IsSound => Names.IsId(Id) && Names.IsVersion(Version) && Text.Length <= LongestText && (Session is null || Names.IsId(Session)) && Piece is not { Length: > LongestPiece }
		&& (About is null || (About.Count <= MostAbout && About.All(static said => said.Key.Length <= 100 && said.Value.Length <= LongestAbout)))
		&& (Marks is null || (Marks.Count <= MostMarks && Marks.All(static mark => mark is { IsSound: true }))) && Saying.IsName(As);

	/// <summary>Whether somebody wrote those words in it, whatever spaces and lines are between them.</summary>
	internal bool Says(string words)
	{
		var wanted = Bare(words);
		return (Marks ?? []).Select(static mark => mark.Text).Prepend(Text).Any(text => Bare(text).Contains(wanted, StringComparison.Ordinal));
	}

	private static string Bare(string text) => string.Concat(text.Where(static letter => !char.IsWhiteSpace(letter)));
}
