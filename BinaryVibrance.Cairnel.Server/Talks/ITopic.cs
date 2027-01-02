namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>Something that is talked about, and that there may be something to decide about.</summary>
internal interface ITopic
{
	/// <summary>What was said about it here, and what there is to decide.</summary>
	Talk? Talk { get; }

	/// <summary>Why there is nothing to decide about it any more, or null if there can be.</summary>
	string? Settled { get; }
}

/// <summary>The same, and how it is another once something is said about it.</summary>
internal interface ITopic<T> : ITopic where T : class, ITopic<T>
{
	/// <summary>When somebody last said that it isn't right yet, if anybody has. What was decided before that may be decided again.</summary>
	DateTime? Doubted { get; }

	/// <summary>Whether somebody has to sign in to say what becomes of it, and no key does.</summary>
	/// <param name="by">Who wants to, or null if they haven't signed in.</param>
	bool NeedsSomebody(string? by);

	/// <summary>It with something else said about it.</summary>
	T With(Talk talk);

	/// <summary>It once something has been done about it, so that what somebody said isn't waiting for a program any more.</summary>
	/// <param name="by">Who did it, or null if it was a program.</param>
	T DealtWith(string? by);

	/// <summary>It once something more has been said about it, with what comes of that.</summary>
	/// <returns>Null if that isn't for whoever says it, or if something that it answers isn't as it was any more.</returns>
	T? Hear(Message message);
}
