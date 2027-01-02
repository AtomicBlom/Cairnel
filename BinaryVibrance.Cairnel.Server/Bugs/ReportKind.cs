namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>What a program says that it reports, as not all of it is a fault, and not all of it was the program's own idea.</summary>
public enum ReportKind
{
	/// <summary>The program found something that is wrong.</summary>
	Fault,

	/// <summary>Whoever runs the game asked for it, and the program passes that on. It is only the program that says so.</summary>
	Request,

	/// <summary>Nothing is wrong, but the program would have it different.</summary>
	Recommendation,
}
