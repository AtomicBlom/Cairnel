namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody, or a program, said at once.</summary>
/// <param name="Id">What its sender made up to call it by, so that one that is sent twice is said once.</param>
/// <param name="By">What they are called, or null if they hadn't signed in.</param>
/// <param name="As">What a program calls itself. Nobody vouches for that.</param>
/// <param name="IsTrusted">Whether it came with the key that speaks for whoever makes the game.</param>
/// <param name="Suggestion">The number of the suggestion that it is about, if it is about one.</param>
/// <param name="Version">The version of that.</param>
/// <param name="Comments">What they say about a few words of what was written before.</param>
/// <param name="Answers">What they say to what was suggested.</param>
public sealed record Message(string Id, DateTime When, string Text, string? By = null, string? As = null, bool IsTrusted = false, int? Suggestion = null, int? Version = null, IReadOnlyList<Comment>? Comments = null, IReadOnlyList<Answer>? Answers = null)
{
	/// <summary>Whether a person said it, and not a program.</summary>
	internal bool IsOwners => By is not null || IsTrusted;

	internal bool IsAbout(Suggestion suggestion) => (Suggestion == suggestion.Number && Version == suggestion.Version) || Answers?.Any(answer => answer.Suggestion == suggestion.Number && answer.Version == suggestion.Version) is true;
}
