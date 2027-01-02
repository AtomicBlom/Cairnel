using System.Text.Json;

namespace BinaryVibrance.Cairnel.Command;

// What the server says, as far as the command makes anything of it

internal enum Fate { Stays, Goes, Comes }

internal enum Says { Yes, No, Words, Talk }

internal sealed record Part(Fate Is, string Text, int? Decision);

internal sealed record Edit(string Name, string? Title, IReadOnlyList<Part> Parts, IReadOnlyList<string>? GoesBy);

internal sealed record Settling(IReadOnlyList<Edit> Pages, string? Why, DateOnly? On, bool IsSlip);

internal sealed record SettledPage(string Name, string Title, int Version, DateTime When, string Text, IReadOnlyList<Part> Parts, IReadOnlyList<string>? GoesBy, IReadOnlyList<int>? ToCheck);

internal sealed record Built(DateTime When, string How);

internal sealed record Decision(int Number, DateTime When, string Title, string Why, IReadOnlyList<Edit> Pages, int Question, string? Said, DateOnly? On, bool IsSlip, IReadOnlyList<int>? Overturns, Built? Built)
{
	public DateOnly Day => On ?? DateOnly.FromDateTime(When.ToUniversalTime());
}

internal sealed record Answered(Says Says, DateTime At, string? Text);

internal sealed record Suggestion(int Number, int Version, DateTime At, string Text, string? Title, IReadOnlyList<string>? Others, string? Who, bool IsPerson, bool IsOwners, bool IsOpen, bool IsWaiting, Answered? Answer, Settling? Settles, IReadOnlyDictionary<string, Settling>? OtherSettles, string? Asks, string? Quote, IReadOnlyList<int>? After);

internal sealed record Remark(string Quote, string Text);

internal sealed record Answer(int Suggestion, Says Says, string? Asked, string? Text);

internal sealed record Message(string Id, DateTime At, string Text, string? Who, bool IsPerson, bool IsOwners, IReadOnlyList<Remark>? Comments, IReadOnlyList<Answer>? Answers);

internal sealed record Closing(DateTime When, string? By, string? Why);

internal sealed record Question(
	int Number, DateTime Came, string Title, string Text, IReadOnlyList<string>? Tags, IReadOnlyList<int>? Reports, IReadOnlyList<string>? Pages, IReadOnlyList<int>? After, DateOnly? Until, string? By, string? As,
	Closing? Closed, IReadOnlyList<int>? Decisions, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard, IReadOnlyDictionary<int, string>? Quotes);

internal sealed record BugText(string? Text);

internal sealed record Bug(string Text, string Version, string? As, string? Kind, string? Piece, IReadOnlyDictionary<string, string>? About, IReadOnlyList<BugText>? Marks)
{
	public string AllText => string.Join('\n', new[] { Text }.Concat((Marks ?? []).Select(static mark => mark.Text)).Where(static text => !string.IsNullOrWhiteSpace(text)));
}

internal sealed record Sender(bool IsTrusted, bool IsProgram);

internal sealed record Sorting(bool IsToDiscuss, IReadOnlyList<string>? Tags, string? Note);

internal sealed record BugFile(string Name, long Length);

internal sealed record Report(int Number, DateTime Came, Bug Bug, IReadOnlyList<BugFile>? Files, Sender? Sender, bool IsVouchedFor, Sorting? Sorting, Closing? Closed, int? SameAs, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard);
