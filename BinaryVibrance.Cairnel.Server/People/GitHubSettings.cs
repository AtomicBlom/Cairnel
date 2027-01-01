namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>What the server is to GitHub, for people to sign in there. It is in the data folder, as <c>github.json</c>, as it holds a secret.</summary>
/// <param name="Id">What GitHub calls the server.</param>
/// <param name="Secret">How the server shows GitHub that it is that one.</param>
/// <param name="Site">Where GitHub is, for somebody with one of their own.</param>
/// <param name="Api">Where that one is asked things.</param>
public sealed record GitHubSettings(string Id, string Secret, string Site = GitHubSettings.PublicSite, string Api = GitHubSettings.PublicApi)
{
	internal const string PublicSite = "https://github.com";
	internal const string PublicApi = "https://api.github.com";

	/// <returns>What the file says, or null if there is none, and nobody can sign in.</returns>
	public static GitHubSettings? In(string path)
	{
		if (!File.Exists(path))
			return null;
		var settings = Json.Read<GitHubSettings>(path);
		return settings.Id.Length > 0 && settings.Secret.Length > 0 ? settings : throw new InvalidDataException($"{path} has no id, or no secret. See docs/installing.md.");
	}
}
