namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>What is the same in every game: the events that the server has to understand, and what any event can say.</summary>
internal static class BuiltIn
{
	/// <summary>Somebody was here.</summary>
	public const string At = "at";

	/// <summary>Somebody got to a thing.</summary>
	public const string Reached = "reached";

	/// <summary>A run began, or goes on.</summary>
	public const string Began = "began";

	/// <summary>It is over.</summary>
	public const string Ended = "ended";

	/// <summary>Something is so now that wasn't before.</summary>
	public const string Traits = "traits";

	/// <summary>The events, each with the names that are its own.</summary>
	public static IReadOnlyDictionary<string, string[]> Events { get; } = new Dictionary<string, string[]>
	{
		[At] = [],
		[Reached] = ["kind", "thing"],
		[Began] = ["run", "map"],
		[Ended] = ["run", "how"],
		[Traits] = ["traits"],
	};

	/// <summary>The names that mean the same in any event, so that no game can have a field called that.</summary>
	public static IReadOnlySet<string> Names { get; } = new HashSet<string> { "event", "time", "piece", "x", "y", "z", "player", "run" };
}
