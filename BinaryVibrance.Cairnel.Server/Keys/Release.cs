namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Which version of Cairnel this is, for the command to know whether the two go together.</summary>
/// <remarks>Only whoever has something to do with a game is told. The key in a game isn't enough, as anybody can find it there.</remarks>
internal static class Release
{
	private const string Version = "Cairnel-Version";
	private const string Oldest = "Cairnel-Oldest-Command";

	// Raise it if a command from before would do something wrong here, or couldn't go on. docs/packages.md says what goes with that
	private const string OldestCommand = "0.7.0";

	public static string Now { get; } = typeof(Release).Assembly.GetName().Version!.ToString(3);

	public static void Tell(HttpContext context, Visitor visitor)
	{
		if (visitor.IsStranger)
			return;
		context.Response.Headers[Version] = Now;
		context.Response.Headers[Oldest] = OldestCommand;
	}
}
