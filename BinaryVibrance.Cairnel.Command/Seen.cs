using System.Text.Json;

namespace BinaryVibrance.Cairnel.Command;

// What the server says, as far as the command makes anything of it

internal enum Fate { Stays, Goes, Comes }

internal enum Says { Yes, No, Words, Talk }

internal sealed record Part(Fate Is, string Text, int? Decision);

internal sealed record Edit(string Name, string? Title, int Was, IReadOnlyList<Part> Parts, IReadOnlyList<string>? GoesBy)
{
	/// <summary>All that it would say after that.</summary>
	public string Text => string.Concat(Parts.Where(static part => part.Is != Fate.Goes).Select(static part => part.Text)).Trim();
}

internal sealed record Settling(IReadOnlyList<Edit> Pages, string? Why, DateOnly? On, bool IsSlip);

internal sealed record SettledPage(string Name, string Title, int Version, DateTime When, string Text, IReadOnlyList<Part> Parts, IReadOnlyList<string>? GoesBy, IReadOnlyList<int>? ToCheck);

internal sealed record Built(DateTime When, string How);

internal sealed record Decision(int Number, DateTime When, string Title, string Why, IReadOnlyList<Edit> Pages, int Question, string? Said, DateOnly? On, bool IsSlip, IReadOnlyList<int>? Overturns, Built? Built)
{
	public DateOnly Day => On ?? DateOnly.FromDateTime(When.ToUniversalTime());
}

internal sealed record Answered(Says Says, DateTime At, string? Text);

internal sealed record Suggestion(int Number, int Version, DateTime At, string Text, string? Title, IReadOnlyList<string>? Others, string? Who, bool IsPerson, bool IsOwners, bool IsOpen, bool IsWaiting, Answered? Answer, Settling? Settles, IReadOnlyDictionary<string, Settling>? OtherSettles, string? Asks, string? Quote, IReadOnlyList<int>? After)
{
	/// <summary>Those that took a yes to another for granted that was answered in some other way since. They have to be made again by that, and nobody can answer them before.</summary>
	public static IReadOnlyList<Suggestion> ToMakeAgain(IReadOnlyList<Suggestion>? all) =>
		(all ?? []).Where(one => one is { IsOpen: true, IsWaiting: false, Answer: null }
			&& all!.Any(first => first is { IsOpen: true, Answer: { Says: Says.No or Says.Words } answer } && answer.At > one.At && one.After?.Contains(first.Number) is true)).ToList();

	/// <summary>Whether it is for a program to do something about what was said.</summary>
	/// <param name="all">All that was suggested for it.</param>
	public static bool IsToAnswer(bool? isHeard, IReadOnlyList<Suggestion>? all) => isHeard is false || ToMakeAgain(all).Count > 0;
}

internal sealed record Remark(string Quote, string Text);

internal sealed record Answer(int Suggestion, Says Says, string? Asked, string? Text);

internal sealed record Message(string Id, DateTime At, string Text, string? Who, bool IsPerson, bool IsOwners, IReadOnlyList<Remark>? Comments, IReadOnlyList<Answer>? Answers);

internal sealed record Closing(DateTime When, string? By, string? Why);

internal sealed record Question(
	int Number, DateTime Came, string Title, string Text, IReadOnlyList<string>? Tags, IReadOnlyList<int>? Reports, IReadOnlyList<string>? Pages, IReadOnlyList<int>? After, DateOnly? Until, string? By, string? As,
	Closing? Closed, IReadOnlyList<int>? Decisions, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard, IReadOnlyDictionary<int, string>? Quotes, IReadOnlyList<string>? Pieces);

internal sealed record Mark(string? Shape, double X, double Y, double ToX, double ToY, string? Text);

internal sealed record Bug(string Text, string Version, string? As, string? Kind, string? Piece, string? Session, double? Time, IReadOnlyDictionary<string, string>? About, IReadOnlyList<Mark>? Marks)
{
	public string AllText => string.Join('\n', new[] { Text }.Concat((Marks ?? []).Select(static mark => mark.Text)).Where(static text => !string.IsNullOrWhiteSpace(text)));
}

internal sealed record Sender(bool IsTrusted, bool IsProgram);

internal sealed record Sorting(bool IsToDiscuss, IReadOnlyList<string>? Tags, string? Note);

internal sealed record BugFile(string Name, long Length);

internal sealed record Finding(string Outcome, string Text, string? Version);

internal sealed record Evidence(DateTime When, Finding Finding, IReadOnlyList<BugFile>? Files, string? By);

internal sealed record Objection(DateTime When, string Text, string? By);

internal sealed record Report(int Number, DateTime Came, Bug Bug, IReadOnlyList<BugFile>? Files, Sender? Sender, bool IsVouchedFor, Sorting? Sorting, Closing? Closed, int? SameAs, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard, IReadOnlyList<Evidence>? Evidence, IReadOnlyList<Objection>? Objections)
{
	/// <summary>Whether a player sent it, and not whoever makes the game or a program that works on it.</summary>
	public bool IsPlayers => Sender is not ({ IsTrusted: true } or { IsProgram: true });

	/// <summary>What shows how it is since it was put right, or null if nobody has done that, or if somebody said since that it isn't right yet.</summary>
	public Evidence? Fix => Evidence?.LastOrDefault(static one => one.Finding.Outcome == "fixed") is { } fix && !(Objections?.LastOrDefault()?.When > fix.When) ? fix : null;
}

internal sealed record Group(string Name, int Version, string Text, DateTime? When, string? By, Closing? Closed, IReadOnlyList<Suggestion>? Suggestions, IReadOnlyList<Message>? Thread, bool? IsHeard);

internal sealed record Computer(string Name, IReadOnlyList<string> Has);

internal sealed record Wait(string For, string Text, DateTime? Until);

internal sealed record BuiltBy(string? Folder, string? Computer, DateTime Since);

internal sealed record SeenPiece(string Name, string State, IReadOnlyList<string>? Parts, IReadOnlyList<Wait>? Waits, int Holds, BuiltBy? Built)
{
	public bool Is(string state) => State.Split(' ')[0].Equals(state, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Something that whoever builds a piece of work has to read.</summary>
internal sealed record Told(string Id, string Is, DateTime At, string Text, string? Who, bool IsPerson, bool IsOwners);

/// <summary>A piece of work that is ours now, with what there is to know for that.</summary>
internal sealed record Handed(Group Group, IReadOnlyList<Told> Told);

internal sealed record Numbered(int Id);

internal sealed record LogLine(DateTime At, string Is, string? Piece, string? Text, string? Who, bool IsPerson, bool IsOwners, int? Id, int? Decision, string? Commit, string? Computer, IReadOnlyList<string>? Plans, IReadOnlyList<string>? Left, bool? IsOver);
