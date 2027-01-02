using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>
/// How what is said about something is sent out: each suggestion with what came of it, and who said what. What is sealed goes along only when somebody
/// asks for that suggestion.
/// </summary>
internal static class SeenTalk
{
	/// <summary>Have everything that is talked about say this beside the rest of it when it is sent out, in the place of how it is kept.</summary>
	public static void AddTo(JsonTypeInfo type)
	{
		if (type.Type == typeof(Answer))
			type.Properties.Single(static property => property.Name.Equals(nameof(Answer.Sealed), StringComparison.OrdinalIgnoreCase)).ShouldSerialize = static (_, _) => false;
		if (!type.Type.IsAssignableTo(typeof(ITopic)))
			return;
		type.Properties.Single(static property => property.PropertyType == typeof(Talk)).ShouldSerialize = static (_, _) => false;
		Add("suggestions", static topic => topic.Talk is { Suggestions.Count: > 0 } talk ? talk.Suggestions.Select(one => See(topic, one)).ToList() : null);
		Add("thread", static topic => topic.Talk is { Messages.Count: > 0 } talk ? talk.Messages.Select(See).ToList() : null);
		Add("isHeard", static topic => topic.Talk?.IsHeard);

		void Add<T>(string name, Func<ITopic, T?> get)
		{
			var property = type.CreateJsonPropertyInfo(typeof(T), name);
			property.Get = topic => get((ITopic)topic);
			property.ShouldSerialize = static (_, value) => value is not null;
			type.Properties.Add(property);
		}
	}

	/// <summary>One suggestion and what came of it, without what is sealed in it.</summary>
	public static Suggested See(ITopic topic, Suggestion one)
	{
		var (talk, isOpen) = (topic.Talk ?? Talk.None, topic.Settled is null);
		return new Suggested(one.Number, one.Version, one.When, one.Text, one.Kind, one.Title, one.Others, one.By ?? one.As, one.By is not null, one.IsOwners,
			isOpen && !one.IsWithdrawn, isOpen && talk.IsWaiting(one), talk.AnswerTo(one) is var (answer, message) ? new Answered(answer.Version, answer.Says, message.When, WordsOf(answer, message)) : null, Settles: one.Settles, OtherSettles: one.OtherSettles, Asks: one.Asks, Quote: one.Quote, After: one.After, Before: one.Before);
	}

	/// <summary>The same with what is sealed in it.</summary>
	/// <param name="open">Gets that, by what <see cref="Seal"/> calls it.</param>
	public static Suggested See(ITopic topic, Suggestion one, Func<string, JsonElement?> open)
	{
		var seen = See(topic, one);
		return seen with
		{
			Contents = one.Sealed > 0 ? open(Seal.Of(one)) : null,
			Answer = topic.Talk?.AnswerTo(one) is ({ Sealed: > 0 }, var message) ? seen.Answer! with { Contents = open(Seal.Of(message)) } : seen.Answer,
		};
	}

	public static Said See(Message one) => new(one.Id, one.When, one.Text, one.By ?? one.As, one.By is not null, one.IsOwners, one.Suggestion ?? (one.Answers is [var only] ? only.Suggestion : null), one.Version ?? (one.Answers is [var its] ? its.Version : null), one.Comments, one.Answers);

	private static string? WordsOf(Answer answer, Message message) => string.Join("\n\n", new[] { answer.Text, message.Text }.Where(static text => !string.IsNullOrEmpty(text))) is { Length: > 0 } words ? words : null;

	/// <param name="Who">What they are called, or what a program calls itself, if that is known.</param>
	/// <param name="IsPerson">Whether somebody made it who had signed in, and who is who they say.</param>
	/// <param name="IsOwners">Whether whoever made it runs the game.</param>
	/// <param name="IsOpen">Whether it can be answered.</param>
	/// <param name="IsWaiting">Whether it waits for whoever runs the game to decide, and not for whoever made it, or for one that it comes after.</param>
	/// <param name="Contents">What is sealed in it.</param>
	/// <param name="Thread">All that was said about the report, if only this one was asked for.</param>
	/// <param name="Settles">What a yes would change in what is settled.</param>
	/// <param name="OtherSettles">What one of the others would, by what that says.</param>
	/// <param name="Asks">What there is to decide, as a question that it answers.</param>
	/// <param name="Quote">The words of the report that it is about.</param>
	/// <param name="After">Those that have to be answered first.</param>
	/// <param name="Before">What whoever runs the game knows of it, if they said something to an earlier version.</param>
	internal sealed record Suggested(
		int Number, int Version, DateTime At, string Text, string? Kind, string? Title, IReadOnlyList<string>? Others, string? Who, bool IsPerson, bool IsOwners, bool IsOpen, bool IsWaiting, Answered? Answer, JsonElement? Contents = null, IReadOnlyList<Said>? Thread = null,
		Settling? Settles = null, IReadOnlyDictionary<string, Settling>? OtherSettles = null, string? Asks = null, string? Quote = null, IReadOnlyList<int>? After = null, Earlier? Before = null);

	/// <param name="Text">What they said along with it, and how they want it.</param>
	/// <param name="Contents">What is sealed in it.</param>
	internal sealed record Answered(int Version, Says Says, DateTime At, string? Text, JsonElement? Contents = null);

	/// <param name="Who">What they are called, or what a program calls itself, if that is known.</param>
	/// <param name="IsPerson">Whether somebody said it who had signed in, and who is who they say.</param>
	/// <param name="IsOwners">Whether whoever said it runs the game.</param>
	/// <param name="Suggestion">The number of the only suggestion that it is about, if it is about one.</param>
	internal sealed record Said(string Id, DateTime At, string Text, string? Who, bool IsPerson, bool IsOwners, int? Suggestion, int? Version, IReadOnlyList<Comment>? Comments, IReadOnlyList<Answer>? Answers);
}
