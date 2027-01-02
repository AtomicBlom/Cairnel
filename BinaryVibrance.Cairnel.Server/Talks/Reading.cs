namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>That somebody has read what was said.</summary>
/// <param name="Until">When the last word was said that they have read.</param>
internal sealed record Reading(DateTimeOffset Until);
