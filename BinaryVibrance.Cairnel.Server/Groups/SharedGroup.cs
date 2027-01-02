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

	string? ITopic.Settled => Closed is not null ? "It has been closed, so there is nothing to decide about it." : null;

	DateTime? ITopic<SharedGroup>.Doubted => null;

	/// <inheritdoc/>
	/// <remarks>Somebody has seen to it already that whatever is in a group may be acted on.</remarks>
	public bool NeedsSomebody(string? by) => false;

	/// <inheritdoc/>
	public SharedGroup With(Talk talk) => this with { Talk = talk };

	/// <inheritdoc/>
	public SharedGroup DealtWith(string? by) => by is null && Talk is { } talk ? With(talk.Hear()) : this;

	/// <inheritdoc/>
	public SharedGroup? Hear(Message message) => message.Answers is not null && Closed is not null ? null : (Talk ?? Talk.None).Say(message) is { } talk ? ReferenceEquals(talk, Talk) ? this : With(talk) : null;

	/// <summary>It with another text. If it was closed, it isn't any more.</summary>
	/// <param name="by">Who wrote that, or null if it was a program.</param>
	internal SharedGroup Rewrite(int version, string text, string? by)
	{
		var state = State().Match(text);
		// The rest of the line may say who or when, which is no step
		var isFurther = state.Success && (Steps is not [.., var last] || !string.Equals(State().Match($"State: {last.State}").Groups["word"].Value, state.Groups["word"].Value, StringComparison.OrdinalIgnoreCase));
		return this with { Version = version, Text = text, When = DateTime.UtcNow, By = by, Closed = null, Steps = isFurther ? Further(state.Groups["state"].Value.TrimEnd(), by) : Steps };
	}

	/// <summary>It once it is done with.</summary>
	internal SharedGroup Close(int version, string? by, string why) => DealtWith(by) with { Version = version, Closed = new Closing(DateTime.UtcNow, by, why), Steps = Further("closed", by) };

	private IReadOnlyList<Step> Further(string state, string? by) => [.. (Steps ?? []).TakeLast(MostSteps - 1), new Step(DateTime.UtcNow, state, by)];

	[GeneratedRegex(@"^State:[ \t]*(?<state>(?<word>[a-z]+)[^\r\n]{0,200})", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex State();
}
