namespace BinaryVibrance.Cairnel.Command;

/// <summary>Whether this command and a server go together. One that is newer than the server asks for what isn't there yet.</summary>
/// <param name="ours">The version of the command.</param>
internal sealed class Release(Version ours)
{
	private const string Update = "dotnet tool update BinaryVibrance.Cairnel.Command --version";

	// Those before it don't say which they are
	private static readonly Version FirstToSay = new(0, 11, 0);

	/// <summary>Why the command can't be used with a server, and what there is to do about it, or null if it can.</summary>
	/// <param name="theirs">The version of the server, or null if it doesn't say.</param>
	/// <param name="oldest">The oldest command that it still goes together with, if it says so.</param>
	public string? Hindrance(Version? theirs, Version? oldest)
	{
		if (theirs is null)
			return $"This command is {ours.ToString(3)}, and the server is from before {FirstToSay}, so it doesn't know all that the command asks for. Whoever runs the server can bring it up to date. Until they have, go back to an older command: {Update} 0.10.0 --allow-downgrade";
		if (ours < oldest)
			return $"This command is {ours.ToString(3)}, which is too old for the server. That is {theirs.ToString(3)}, and takes {oldest.ToString(3)} or newer: {Update} {theirs.ToString(3)}";
		return IsNewer(ours, theirs) ? $"This command is {ours.ToString(3)}, and the server only {theirs.ToString(3)}, so it doesn't know all that the command asks for. Whoever runs the server can bring it up to date. Until they have, go back to the command that goes with it: {Update} {theirs.ToString(3)} --allow-downgrade" : null;
	}

	/// <summary>That there is a newer command that goes with the server, if there is. This one still does as well.</summary>
	public string? Notice(Version theirs) => IsNewer(theirs, ours) ? $"(The server is {theirs.ToString(3)} by now, and this command {ours.ToString(3)}. It still works, but doesn't have all that is new: {Update} {theirs.ToString(3)})" : null;

	// What only puts something right takes nothing away and adds nothing
	private static bool IsNewer(Version one, Version other) => (one.Major, one.Minor).CompareTo((other.Major, other.Minor)) > 0;
}
