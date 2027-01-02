namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody, or a program, said at once.</summary>
/// <param name="Id">What its sender made up to call it by, so that one that is sent twice is said once.</param>
/// <param name="From">Tells its sender from everybody else, whatever they call themselves. It is never sent out.</param>
/// <param name="By">What they are called, or null if they hadn't signed in.</param>
/// <param name="As">What a program calls itself. Nobody vouches for that.</param>
/// <param name="IsOwners">Whether it came from whoever runs the game, signed in or with the key that speaks for them.</param>
/// <param name="Suggestion">The number of the suggestion that it is about, if it is about one.</param>
/// <param name="Version">The version of that.</param>
/// <param name="Comments">What they say about a few words of what was written before.</param>
/// <param name="Answers">What they say to what was suggested.</param>
public sealed record Message(string Id, DateTime When, string Text, string From, string? By = null, string? As = null, bool IsOwners = false, int? Suggestion = null, int? Version = null, IReadOnlyList<Comment>? Comments = null, IReadOnlyList<Answer>? Answers = null)
{
	/// <summary>Whether a person said it, and not a program.</summary>
	internal bool IsPersons => By is not null || IsOwners;

	/// <summary>How many letters there are in it.</summary>
	internal int Length => Text.Length + (Comments?.Sum(static comment => comment.Quote.Length + comment.Text.Length) ?? 0) + (Answers?.Sum(static answer => (answer.Text?.Length ?? 0) + (answer.Asked?.Length ?? 0)) ?? 0);

	internal bool IsAbout(Suggestion suggestion) => (Suggestion == suggestion.Number && Version == suggestion.Version) || Answers?.Any(answer => answer.Suggestion == suggestion.Number && answer.Version == suggestion.Version) is true;
}
