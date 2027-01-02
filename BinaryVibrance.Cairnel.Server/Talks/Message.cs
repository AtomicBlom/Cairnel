namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody, or a program, said at once.</summary>
/// <param name="Id">What its sender made up to call it by, so that one that is sent twice is said once.</param>
/// <param name="By">What they are called, or null if it was a program.</param>
/// <param name="As">What a program calls itself. Nobody vouches for that.</param>
/// <param name="Comments">What they say about a few words of what was written before.</param>
/// <param name="Answers">What they say to what was suggested.</param>
public sealed record Message(string Id, DateTime When, string Text, string? By = null, string? As = null, IReadOnlyList<Comment>? Comments = null, IReadOnlyList<Answer>? Answers = null);
