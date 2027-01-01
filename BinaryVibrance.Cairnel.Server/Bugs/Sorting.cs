namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What whoever sorts bug reports made of one. The server only keeps it, for whoever looks for it later.</summary>
/// <param name="IsToDiscuss">Whether it has to be talked over before anything is done about it.</param>
/// <param name="Tags">What it is about, such as who or where, in words that whoever sent it may not have used.</param>
/// <param name="Note">What is known about it, and what there is to settle.</param>
public sealed record Sorting(bool IsToDiscuss, IReadOnlyList<string> Tags, string? Note = null)
{
	internal static readonly Sorting None = new(false, []);

	/// <summary>It with some of it changed, and the rest as it was.</summary>
	internal Sorting With(SortingChange change) => new(change.IsToDiscuss ?? IsToDiscuss, change.Tags is { } tags ? [.. tags.Select(static tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)] : Tags, change.Note is { } note ? note.Trim() is { Length: > 0 } said ? said : null : Note);
}
