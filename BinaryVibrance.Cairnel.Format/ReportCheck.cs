using System.Text.Json;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>Holds a report against the version that it is in, as one that asks for something that isn't there would only ever be empty.</summary>
internal sealed partial class ReportCheck(KnownVersion version, Action<string> problem)
{
	/// <summary>What goes for any event, beside what is its own.</summary>
	private static readonly string[] Always = ["piece", "group", "player", "session", "run", "x", "y", "z"];
	private static readonly string[] Counted = ["events", "players", "sessions"];

	public void Look(JsonElement said, string id)
	{
		Report report;
		try
		{
			report = said.Deserialize<Report>(FormatJson.Options)!;
		}
		catch (JsonException e)
		{
			problem($"The report {id} can't be made out. {e.Message}");
			return;
		}
		switch (report.Show)
		{
			case ReportShape.Funnel:
				Funnel(report);
				break;
			case ReportShape.Missed:
				Words(report, report.Notice?.Say, ["title", "piece", "passed"]);
				break;
			default:
				Rows(report);
				break;
		}
	}

	private void Funnel(Report report)
	{
		if (report.Steps is not { Count: > 0 } steps)
			Say(report, "has no steps.");
		else if (steps.Any(static step => step.Any is null == step.Each is null))
			Say(report, "has a step that isn't for any of some things, or for each of them.");
		foreach (var step in (report.Steps ?? []).Where(step => (step.Any ?? step.Each) is { } like && !version.HasAny(like)))
			Say(report, $"has the step {step.Title}, and there is nothing that is like that.");
		Words(report, report.Notice?.Say, ["before", "had", "after", "have"]);
	}

	private void Rows(Report report)
	{
		if (report.Of is not { } of || report.By is not { Count: > 0 } by || report.Columns is not { Count: > 0 } columns)
		{
			Say(report, "needs an event that it is of, something that it goes by, and a column.");
			return;
		}
		if (FieldsOf(of) is not { } fields)
		{
			Say(report, $"is of the event {of}, and the version has none that is called that.");
			return;
		}
		foreach (var column in columns)
		{
			var counts = column.Count ?? column.Share;
			string?[] measures = [column.Count, column.Share, column.Middle, column.Mean, column.Sum, column.Least, column.Most];
			if (measures.Count(static measure => measure is not null) != 1)
				Say(report, $"has the column {column.Title}, which has to be one of count, share, middle, mean, sum, least and most.");
			else if (counts is not null && !Counted.Contains(counts))
				Say(report, $"counts {counts}, and only events, players and sessions can be counted.");
		}
		var asked = by.Concat(report.Last ?? []).Append(report.Split).Concat(columns.SelectMany(static column => (string?[])[column.Middle, column.Mean, column.Sum, column.Least, column.Most])).OfType<string>()
			.Concat(FieldsIn(report, report.Where)).Concat(columns.SelectMany(column => FieldsIn(report, column.Where)));
		foreach (var field in asked.Distinct().Where(field => !fields.Contains(field)))
			Say(report, $"asks for {field}, and {(of == "*" ? "not every event has that" : $"the event {of} has no field called that")}.");

		var titles = columns.Select(static column => column.Title).ToList();
		if (titles.Distinct().Count() < titles.Count)
			Say(report, "has two columns with the same title.");
		foreach (var title in new[] { report.Sort, report.Only, report.Notice?.By, report.Notice?.Of }.OfType<string>().Concat(report.Notice?.From?.Keys ?? []).Distinct().Where(title => !titles.Contains(title)))
			Say(report, $"has no column with the title {title}.");
		if (report.Notice is { By: null })
			Say(report, "doesn't say which column its notice goes by.");
		Words(report, report.Notice?.Say, [.. titles, "row", "split"]);
	}

	/// <summary>Every name that means something for an event, or null if the version has none that is called that.</summary>
	private HashSet<string>? FieldsOf(string name)
	{
		if (name == "*")
			return [.. Always, .. version.Version.Traits.Keys];
		if (!BuiltIn.Events.TryGetValue(name, out var own) & !version.Version.Events.TryGetValue(name, out var kind))
			return null;
		return [.. Always, .. version.Version.Traits.Keys, .. own ?? [], .. kind?.Fields?.Keys ?? []];
	}

	private IEnumerable<string> FieldsIn(Report report, JsonElement? where)
	{
		if (where is not { } wanted)
			return [];
		var all = wanted.ValueKind == JsonValueKind.Array ? [.. wanted.EnumerateArray()] : new List<JsonElement> { wanted };
		if (all.All(static one => one.ValueKind == JsonValueKind.Object && one.EnumerateObject().All(static field => IsWanted(field.Value))))
			return all.SelectMany(static one => one.EnumerateObject().Select(static field => field.Name));
		Say(report, "has a where that isn't a value for each field, or how much it is over or under, or a list of those.");
		return [];
	}

	private static bool IsWanted(JsonElement value) => value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
		|| (value.ValueKind == JsonValueKind.Object && value.GetPropertyCount() > 0 && value.EnumerateObject().All(static limit => limit.Name is "over" or "under" && limit.Value.ValueKind == JsonValueKind.Number));

	private void Words(Report report, string? say, IReadOnlyList<string> known)
	{
		foreach (var word in WordsIn(say).Where(word => !known.Contains(word)))
			Say(report, $"says {{{word}}}, and there is nothing that is called that.");
	}

	/// <summary>What is in brackets in a sentence.</summary>
	public static IEnumerable<string> WordsIn(string? say) => Word().Matches(say ?? "").Select(static word => word.Groups[1].Value).Distinct();

	private void Say(Report report, string what) => problem($"The report {report.Id} {what}");

	[GeneratedRegex(@"\{([^{}]+)\}")]
	private static partial Regex Word();
}
