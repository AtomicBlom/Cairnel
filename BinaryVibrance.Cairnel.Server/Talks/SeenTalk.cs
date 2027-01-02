using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using BinaryVibrance.Cairnel.Server.Bugs;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// How what is said about a bug report is sent out: each suggestion with what came of it, and who said what. What is sealed goes along only when
/// somebody asks for one suggestion.
/// </summary>
internal static class SeenTalk
{
	/// <summary>Have every bug report that is sent out say this beside the rest of it, in the place of how it is kept.</summary>
	public static void AddTo(JsonTypeInfo type)
	{
		if (type.Type == typeof(Answer))
			type.Properties.Single(static property => property.Name.Equals(nameof(Answer.Sealed), StringComparison.OrdinalIgnoreCase)).ShouldSerialize = static (_, _) => false;
		if (type.Type != typeof(KeptBug))
			return;
		type.Properties.Single(static property => property.PropertyType == typeof(Talk)).ShouldSerialize = static (_, _) => false;
		Add("suggestions", static bug => bug.Talk is { Suggestions.Count: > 0 } talk ? talk.Suggestions.Select(one => See(bug, talk, one)).ToList() : null);
		Add("thread", static bug => bug.Talk is { Messages.Count: > 0 } talk ? talk.Messages.Select(See).ToList() : null);
		Add("isHeard", static bug => bug.Talk?.IsHeard);

		void Add<T>(string name, Func<KeptBug, T?> get)
		{
			var property = type.CreateJsonPropertyInfo(typeof(T), name);
			property.Get = bug => get((KeptBug)bug);
			property.ShouldSerialize = static (_, value) => value is not null;
			type.Properties.Add(property);
		}
	}

	/// <summary>One suggestion, with all that is in it.</summary>
	/// <param name="open">Gets what is sealed, by what <see cref="Seal"/> calls it.</param>
	public static Suggested See(KeptBug bug, Suggestion suggestion, Func<string, JsonElement?> open)
	{
		var talk = bug.Talk ?? Talk.None;
		var seen = See(bug, talk, suggestion);
		return seen with
		{
			Contents = suggestion.Sealed > 0 ? open(Seal.Of(suggestion)) : null,
			Answer = talk.AnswerTo(suggestion) is ({ Sealed: > 0 }, var message) ? seen.Answer! with { Contents = open(Seal.Of(message)) } : seen.Answer,
			Thread = [.. talk.Messages.Select(See)],
		};
	}

	private static Suggested See(KeptBug bug, Talk talk, Suggestion one) => new(one.Number, one.Version, one.When, one.Text, one.Kind, one.Title, one.Others, one.By ?? one.As, one.By is not null,
		bug.Closed is null && !one.IsWithdrawn, bug.Closed is null && talk.IsWaiting(one), talk.AnswerTo(one) is var (answer, message) ? new Answered(answer.Version, answer.Says, message.When, WordsOf(answer, message)) : null);

	private static Said See(Message one) => new(one.Id, one.When, one.Text, one.By ?? one.As, one.IsOwners, one.Suggestion ?? (one.Answers is [var only] ? only.Suggestion : null), one.Version ?? (one.Answers is [var its] ? its.Version : null), one.Comments, one.Answers);

	private static string? WordsOf(Answer answer, Message message) => string.Join("\n\n", new[] { answer.Text, message.Text }.Where(static text => !string.IsNullOrEmpty(text))) is { Length: > 0 } words ? words : null;

	/// <param name="Who">What they are called, or what a program calls itself, if that is known.</param>
	/// <param name="IsOwners">Whether a person made it, and not a program.</param>
	/// <param name="IsOpen">Whether it can be answered.</param>
	/// <param name="IsWaiting">Whether it waits for somebody to decide, and not for whoever made it.</param>
	/// <param name="Contents">What is sealed in it.</param>
	/// <param name="Thread">All that was said about the report.</param>
	internal sealed record Suggested(int Number, int Version, DateTime At, string Text, string? Kind, string? Title, IReadOnlyList<string>? Others, string? Who, bool IsOwners, bool IsOpen, bool IsWaiting, Answered? Answer, JsonElement? Contents = null, IReadOnlyList<Said>? Thread = null);

	/// <param name="Text">What they said along with it, and how they want it.</param>
	/// <param name="Contents">What is sealed in it.</param>
	internal sealed record Answered(int Version, Says Says, DateTime At, string? Text, JsonElement? Contents = null);

	/// <param name="Who">What they are called, or what a program calls itself, if that is known.</param>
	/// <param name="IsOwners">Whether a person said it, and not a program.</param>
	/// <param name="Suggestion">The number of the only suggestion that it is about, if it is about one.</param>
	internal sealed record Said(string Id, DateTime At, string Text, string? Who, bool IsOwners, int? Suggestion, int? Version, IReadOnlyList<Comment>? Comments, IReadOnlyList<Answer>? Answers);
}
