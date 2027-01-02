namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What the files are called that what is sealed is kept in, each beside the bug report that it belongs to. So it isn't held in memory.</summary>
internal static class Seal
{
	public static string Of(Suggestion suggestion) => $"suggestion-{suggestion.Number}";

	public static string Of(Message message) => $"answer-{message.Id}";
}
