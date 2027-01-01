using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>What things can be called.</summary>
public static partial class Names
{
	/// <summary>Whether it is a SHA-256, as files are known by.</summary>
	public static bool IsHash(string text) => Hash().IsMatch(text);

	/// <summary>Whether it is something that a game made up to call a session, a copy of itself, a run or a bug report by.</summary>
	public static bool IsId(string text) => Id().IsMatch(text);

	/// <summary>Whether a version can be called that.</summary>
	public static bool IsVersion(string text) => Version().IsMatch(text);

	[GeneratedRegex(@"\A[0-9a-f]{64}\z")]
	private static partial Regex Hash();

	[GeneratedRegex(@"\A[0-9a-f]{32}\z")]
	private static partial Regex Id();

	[GeneratedRegex(@"\A[a-z0-9][a-z0-9._-]{0,79}\z")]
	private static partial Regex Version();
}
