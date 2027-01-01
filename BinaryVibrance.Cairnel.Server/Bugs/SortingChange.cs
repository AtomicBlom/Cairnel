namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>
/// What is to be different about a <see cref="Sorting"/>. What is null stays as it is, so that two who change one report at once don't undo each
/// other's.
/// </summary>
/// <param name="Note">An empty one takes the note away.</param>
public sealed record SortingChange(bool? IsToDiscuss = null, IReadOnlyList<string>? Tags = null, string? Note = null)
{
	private const int MostTags = 40;
	private const int LongestTag = 60;
	private const int LongestNote = 50_000;

	internal bool IsSound => Note is not { Length: > LongestNote }
		&& Tags is not { Count: > MostTags } && Tags?.All(static tag => !string.IsNullOrWhiteSpace(tag) && tag.Length <= LongestTag && !tag.Any(char.IsControl)) is not false;
}
