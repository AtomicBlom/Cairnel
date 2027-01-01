namespace BinaryVibrance.Cairnel.Client;

/// <summary>What a version can be called, as the server has it.</summary>
internal static class VersionName
{
	public const string Rule = "A version's name is made of a to z, 0 to 9, dots, hyphens and underscores, begins with a letter or a number, and is at most 80 long.";

	public static bool IsOne(string text) =>
		text is { Length: > 0 and <= 80 } && char.IsAsciiLetterOrDigit(text[0]) && text.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter is '.' or '-' or '_');
}
