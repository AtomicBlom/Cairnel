using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What a game says in a bug report, beside the files that come with it.</summary>
/// <param name="Id">What the game made up to call it by, so that one that is sent twice is one.</param>
/// <param name="Made">When it was made.</param>
/// <param name="Text">What the player wrote, or what a crash said.</param>
/// <param name="Session">The session that it was made in, if that is being recorded.</param>
/// <param name="IsCrash">Whether the game sent it by itself, because it crashed.</param>
/// <param name="About">Whatever else the game wants to say, such as where the player was.</param>
public sealed record Bug(string Id, string Version, DateTimeOffset Made, string Text = "", string? Session = null, bool IsCrash = false, IReadOnlyDictionary<string, string>? About = null)
{
	private const int LongestText = 10_000;
	private const int LongestAbout = 2_000;
	private const int MostAbout = 50;

	/// <summary>Whether a game would say that.</summary>
	[JsonIgnore]
	public bool IsSound => Incoming.IsId(Id) && Versions.VersionStore.IsName(Version) && Text.Length <= LongestText && (Session is null || Incoming.IsId(Session))
		&& (About is null || (About.Count <= MostAbout && About.All(static said => said.Key.Length <= 100 && said.Value.Length <= LongestAbout)));
}
