namespace BinaryVibrance.Cairnel.Format;

/// <summary>How the answer to a report is shown.</summary>
public enum ReportShape
{
	/// <summary>A row for each, with all of its columns.</summary>
	Table,

	/// <summary>A bar for each, as long as its first column.</summary>
	Bars,

	/// <summary>How many players got to each of some things, those that most got to first.</summary>
	Funnel,

	/// <summary>What nobody has got to, what most players walked past first.</summary>
	Missed,
}
