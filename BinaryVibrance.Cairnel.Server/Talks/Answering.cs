using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody sends to answer one suggestion, from a program that shows it to them.</summary>
/// <param name="Version">The one that they saw.</param>
/// <param name="Text">What they say along with it, which everybody can read.</param>
/// <param name="Contents">Whatever that program makes of it, which the server hands out again and never looks into.</param>
internal sealed record Answering(int Version, Says Says, string? Text = null, JsonElement? Contents = null)
{
	private const int MostSealed = 64 << 10;

	public bool IsSound => Enum.IsDefined(Says) && Text is not { Length: > Saying.LongestText } && Seal.LengthOf(Contents) <= MostSealed
		&& (Says is Says.Yes or Says.No || !string.IsNullOrWhiteSpace(Text) || (Says == Says.Words && Contents is not null));

	/// <summary>It as it is kept.</summary>
	/// <param name="visitor">Who says it.</param>
	public Message From(int suggestion, Visitor visitor) => new($"{Guid.NewGuid():N}", DateTime.UtcNow, Text?.Trim() ?? "", visitor.Name, visitor.Person?.Name, IsOwners: visitor.Decides, Suggestion: suggestion, Version: Version, Answers: [new Answer(suggestion, Version, Says, Sealed: Seal.LengthOf(Contents) ?? 0)]);

	/// <summary>Whether somebody has said just this already, as they may not have heard that it came through.</summary>
	/// <param name="answer">What was said last.</param>
	/// <param name="contents">What is sealed in that.</param>
	public bool IsSame(Answer answer, Message message, JsonElement? contents) => answer.Says == Says && answer.Text is null && message is { Comments: null, Answers.Count: 1 } && message.Text == (Text?.Trim() ?? "")
		&& (contents is { } was && Contents is { } now ? JsonElement.DeepEquals(was, now) : contents is null && Contents is null);
}
