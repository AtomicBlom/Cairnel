namespace BinaryVibrance.Cairnel.Server.Games;

/// <summary>What its owner says of a game.</summary>
/// <param name="Files">
/// Where the files of its repository can be seen, with <c>{path}</c> where the path of one goes, so that whatever is written about the game can have links to them.
/// Nothing at all takes it away, and null leaves it as it is.
/// </param>
public sealed record GameSettings(string Title, Room? Room = null, string? Files = null)
{
	private const int LongestFiles = 300;

	/// <summary>Whether the page can make a link of it. Nobody can have whoever reads the page run anything, or be sent somewhere that isn't what it says.</summary>
	internal bool HasSoundFiles => Files is null or "" || (Files.Length <= LongestFiles && Files.Split("{path}") is [var before, _] && before.Count(static letter => letter == '/') >= 3 && Uri.TryCreate(Files.Replace("{path}", "a"), UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps);
}
