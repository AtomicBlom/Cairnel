using System.Globalization;
using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Groups;

/// <summary>Bug reports that are fixed together, and all that is known about them, as whoever sorted them wrote it.</summary>
/// <param name="Version">Changes each time that the text does, and is never the same again.</param>
/// <param name="When">When the text was last written, if that is known.</param>
/// <param name="By">What whoever did that is called, or null if it was a program.</param>
/// <param name="Steps">How it got as far as it is, oldest first, as far as that is known.</param>
/// <param name="Closed">That it is done with, if it is.</param>
/// <param name="Talk">What was said about it here, and what there is to decide.</param>
public sealed partial record SharedGroup(string Name, int Version, string Text, DateTime? When = null, string? By = null, IReadOnlyList<Step>? Steps = null, Closing? Closed = null, Talk? Talk = null) : ITopic<SharedGroup>
{
	private const int MostSteps = 100;
	private const int LongestWhy = 2000;

	string? ITopic.Settled => Closed is not null ? "It has been closed, so nothing comes any more of what is said about it. Begin it again first." : null;

	DateTime? ITopic<SharedGroup>.Doubted => null;

	/// <summary>The bug reports that its text says are in it.</summary>
	internal IEnumerable<int> Numbers => Number().Matches(Reports().Match(Text).Value).Select(static number => int.Parse(number.ValueSpan, CultureInfo.InvariantCulture));

	/// <inheritdoc/>
	public SharedGroup With(Talk talk) => this with { Talk = talk };

	/// <inheritdoc/>
	public SharedGroup DealtWith(string? by) => by is null && Talk is { } talk ? With(talk.Hear()) : this;

	/// <summary>It once a program has done something about what it knew that somebody said.</summary>
	/// <param name="read">The last message that it had read, or null if it doesn't say that it has done anything about any.</param>
	internal SharedGroup DealtWithUntil(Guid? read) => read is { } last && Talk is { } talk ? With(talk.HearUntil($"{last:N}")) : this;

	/// <inheritdoc/>
	/// <remarks>Once it is closed, nobody looks any more whether there is something new in it.</remarks>
	public SharedGroup? Hear(Message message)
	{
		var talk = Talk ?? Talk.None;
		if (Closed is not null)
			return talk.Messages.Any(said => said.Id == message.Id) ? this : null;
		return talk.Say(message) is { } more ? ReferenceEquals(more, Talk) ? this : With(more) : null;
	}

	/// <summary>It with another text. If it was closed, it isn't any more.</summary>
	/// <param name="by">Who wrote that, or null if it was a program.</param>
	internal SharedGroup Rewrite(int version, string text, string? by)
	{
		// Nobody wrote down how far it was before, if it is from before that was done
		var (state, before) = (State().Match(text), Steps is [.., var last] ? $"State: {last.State}" : Version > 0 ? Text : "");
		// The rest of the line may say who or when, which is no step
		var isFurther = state.Success && !string.Equals(State().Match(before).Groups["word"].Value, state.Groups["word"].Value, StringComparison.OrdinalIgnoreCase);
		// One that somebody only gives back still says why it was sent back before that
		var why = state.Groups["word"].ValueSpan.Equals("ready", StringComparison.OrdinalIgnoreCase) && SentBack().Matches(text) is [.., var newest] all && all.Count > SentBack().Count(Text) ? newest.Groups["why"].Value : null;
		return this with { Version = version, Text = text, When = DateTime.UtcNow, By = by, Closed = null, Steps = isFurther ? Further(state.Groups["state"].Value.TrimEnd(), by, why) : Steps };
	}

	/// <summary>It once it is done with.</summary>
	internal SharedGroup Close(int version, string? by, string why) => DealtWith(by) with { Version = version, Closed = new Closing(DateTime.UtcNow, by, why), Steps = Further("closed", by, why) };

	private IReadOnlyList<Step> Further(string state, string? by, string? why) => [.. (Steps ?? []).TakeLast(MostSteps - 1), new Step(DateTime.UtcNow, state, by, why?.Trim() is { Length: > 0 } words ? words.Length > LongestWhy ? $"{words[..LongestWhy]}…" : words : null)];

	[GeneratedRegex(@"^State:[ \t]*(?<state>(?<word>[a-z]+)[^\r\n]{0,200})", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex State();

	// Up to the next heading, and up to what was done about it since
	[GeneratedRegex(@"^\*\*Sent back:\*\*(?<why>.*?)(?=^\*\*Sent back:\*\*|^#|^- \*\*|\z)", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
	private static partial Regex SentBack();

	[GeneratedRegex(@"^Reports:[^\r\n]*", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex Reports();

	// As many digits as a number can have
	[GeneratedRegex(@"(?<![0-9])[0-9]{1,9}(?![0-9])", RegexOptions.CultureInvariant)]
	private static partial Regex Number();
}
