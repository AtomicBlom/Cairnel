namespace BinaryVibrance.Cairnel.Server.Settled;

/// <summary>A sentence of a page, with whatever stands between it and the next one.</summary>
/// <param name="Is">What becomes of it.</param>
/// <param name="Decision">The decision that put it there, or null if it isn't there yet.</param>
public sealed record Part(Fate Is, string Text, int? Decision = null);

/// <summary>What becomes of a sentence when a page is changed.</summary>
public enum Fate
{
	Stays,
	Goes,
	Comes,
}
