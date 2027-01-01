using System.Text.Json;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>A question that is asked of the events, and how to show the answer.</summary>
/// <param name="Id">What the page calls it in an address.</param>
/// <param name="Note">A line to go below the title.</param>
/// <param name="Of">The event that is counted, or <c>*</c> for every one of them.</param>
/// <param name="By">What makes a row: fields of the event, or what goes for any event, such as <c>piece</c> or a trait.</param>
/// <param name="Split">A field whose values are counted within each row.</param>
/// <param name="Last">Only the last event of each of these counts, such as the last of each <c>player</c>.</param>
/// <param name="Where">Only events that are like this count: see <see cref="Column"/>.</param>
/// <param name="Sort">The column that the rows go by, the most first.</param>
/// <param name="Only">A column that a row has to have something in.</param>
/// <param name="Head">What to put over the names of the rows.</param>
/// <param name="Steps">What a funnel is made of.</param>
public sealed record Report(
	string Id, string Title, ReportShape Show, string? Note = null, string? Of = null, IReadOnlyList<string>? By = null, string? Split = null, IReadOnlyList<string>? Last = null, JsonElement? Where = null,
	IReadOnlyList<Report.Column>? Columns = null, string? Sort = null, string? Only = null, string? Head = null, IReadOnlyList<Report.Step>? Steps = null, Report.Remark? Notice = null)
{
	/// <summary>A number for each row. It says exactly one of the things that it can be.</summary>
	/// <param name="Count">How many <c>events</c>, <c>players</c> or <c>sessions</c>.</param>
	/// <param name="Share">The same, as a share of all of those in the row.</param>
	/// <param name="Middle">A field, of which half are more and half are less.</param>
	/// <param name="Where">
	/// Only events that are like this: a value for each field, or <c>{ "over": 45 }</c> or <c>{ "under": 45 }</c>. A list of several is any of them.
	/// </param>
	public sealed record Column(string Title, string? Count = null, string? Share = null, string? Middle = null, string? Mean = null, string? Sum = null, string? Least = null, string? Most = null, JsonElement? Where = null);

	/// <summary>A step of a funnel, which is how many players have got to some things.</summary>
	/// <param name="Title">With <c>{title}</c> in it for that of the thing, if it is a step for each.</param>
	/// <param name="Any">One step, for getting to any thing that is like this.</param>
	/// <param name="Each">A step for each thing that is like this.</param>
	public sealed record Step(string Title, Like? Any = null, Like? Each = null);

	/// <summary>Which things are meant.</summary>
	public sealed record Like(string? Kind = null, string? Group = null, string? Name = null);

	/// <summary>A sentence to open with, for when something stands out.</summary>
	/// <param name="Say">
	/// The sentence, with columns in brackets, <c>{row}</c> for what the row is called, and <c>{split}</c> for what there is most of in it.
	/// A funnel has <c>{before}</c>, <c>{had}</c>, <c>{after}</c> and <c>{have}</c>, and what was missed <c>{title}</c>, <c>{piece}</c> and <c>{passed}</c>.
	/// </param>
	/// <param name="By">The column whose most stands out.</param>
	/// <param name="Of">A column that it is a share of.</param>
	/// <param name="Least">Whether it is the least that stands out.</param>
	/// <param name="From">How much there has to be in some columns before anything is said.</param>
	/// <param name="Kinds">The kinds of thing that are worth saying that nobody got to.</param>
	public sealed record Remark(string Say, string? By = null, string? Of = null, bool Least = false, IReadOnlyDictionary<string, double>? From = null, IReadOnlyList<string>? Kinds = null);
}
