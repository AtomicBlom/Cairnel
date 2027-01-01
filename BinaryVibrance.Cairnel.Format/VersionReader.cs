using System.Text.Json;
using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Format.Fields;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>Reads a version and its files, and says everything that is wrong with them, so that whoever made it sees it all at once.</summary>
/// <param name="files">Opens the file with a hash, or says null if there is none.</param>
public sealed partial class VersionReader(Func<string, Stream?> files)
{
	private readonly List<string> _problems = [];

	public IReadOnlyList<string> Problems => _problems;

	/// <returns>The version, which is only whole if there are no <see cref="Problems"/>, or null if it can't be made out at all.</returns>
	public KnownVersion? Read(JsonElement said)
	{
		GameVersion version;
		try
		{
			version = said.Deserialize<GameVersion>(FormatJson.Options) ?? throw new JsonException("There is nothing in it.");
		}
		catch (JsonException e)
		{
			_problems.Add(e.Message);
			return null;
		}
		var things = version.Things is { } list ? FileOf<List<Thing>>(list, "things") ?? [] : [];
		var maps = version.Maps.Select(map => FileOf<Map>(map.File, $"the map {map.Name}")).OfType<Map>().ToList();
		var known = new KnownVersion(version, things, maps);

		Once("map", version.Maps.Select(static map => map.Name));
		Once("piece", maps.SelectMany(static map => map.Pieces).Select(static piece => piece.Name));
		Once("thing", things.Select(static thing => $"{thing.Name}, of the kind {thing.Kind}"));
		Once("report", version.Reports.Select(NameOf));
		foreach (var thing in things.Where(thing => thing.Piece is { } piece && !known.HasPiece(piece)))
			_problems.Add($"The thing {thing.Name} is in {thing.Piece}, and no map has a piece called that.");
		foreach (var (name, kind) in version.Events)
			CheckEvent(known, name, kind);
		foreach (var (name, trait) in version.Traits)
		{
			CheckName("trait", name);
			CheckKinds(known, $"The trait {name}", trait);
		}
		foreach (var trait in version.LeaveOut.Keys.Where(trait => !version.Traits.ContainsKey(trait)))
			_problems.Add($"Sessions are left out by the trait {trait}, and there is none.");
		foreach (var kind in version.Kinds.Keys.Where(kind => !known.HasKind(kind)))
			_problems.Add($"The kind {kind} has a title, and there is nothing of that kind.");
		foreach (var piece in maps.SelectMany(static map => map.Pieces).Where(static piece => piece.Draw is { Rows: var rows } && rows.Any(row => row.Length != rows[0].Length)))
			_problems.Add($"The rows that the piece {piece.Name} is drawn with aren't equally long.");
		var reports = new ReportCheck(known, _problems.Add);
		foreach (var report in version.Reports.Where(IsReport))
			reports.Look(report, NameOf(report));
		return known;
	}

	private void CheckEvent(KnownVersion version, string name, EventKind kind)
	{
		CheckName("event", name);
		if (kind.Means < 1)
			_problems.Add($"What the event {name} means is counted from 1.");
		if (name == BuiltIn.Traits)
			_problems.Add("The event traits says what the traits are now, and has no fields of its own.");
		foreach (var (field, holds) in kind.Fields ?? new Dictionary<string, Field>())
		{
			CheckName("field", field);
			if (BuiltIn.Names.Contains(field) || BuiltIn.Events.GetValueOrDefault(name)?.Contains(field) is true)
				_problems.Add($"The event {name} can't have a field called {field}, as that means the same in every game.");
			CheckKinds(version, $"The field {field} of the event {name}", holds);
		}

		foreach (var word in ReportCheck.WordsIn(kind.Say).Where(word => kind.Fields?.ContainsKey(word) is not true && BuiltIn.Events.GetValueOrDefault(name)?.Contains(word) is not true))
			_problems.Add($"The event {name} says {{{word}}}, and has no field called that.");
	}

	private void CheckName(string what, string name)
	{
		if (!Name().IsMatch(name))
			_problems.Add($"The {what} \"{name}\" needs another name: a small letter, then letters, numbers or hyphens, and at most 40 in all.");
	}

	private void CheckKinds(KnownVersion version, string what, Field field)
	{
		foreach (var kind in field.Kinds.Where(kind => !version.HasKind(kind)))
			_problems.Add($"{what} is a thing of the kind {kind}, and there is none.");
	}

	private void Once(string what, IEnumerable<string> names)
	{
		foreach (var twice in names.CountBy(static name => name).Where(static name => name.Value > 1))
			_problems.Add($"There is more than one {what} called {twice.Key}.");
	}

	private string NameOf(JsonElement report)
	{
		if (IsReport(report))
			return report.GetProperty("id").GetString()!;
		_problems.Add("A report has an id and a title.");
		return $"{Guid.NewGuid()}";
	}

	private static bool IsReport(JsonElement report)
	{
		return report.ValueKind == JsonValueKind.Object && Has("id") && Has("title");

		bool Has(string name) => report.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String;
	}

	private T? FileOf<T>(string hash, string what) where T : class
	{
		using var file = files(hash);
		if (file is null)
		{
			_problems.Add($"The file of {what} isn't here: {hash}");
			return null;
		}
		try
		{
			return JsonSerializer.Deserialize<T>(file, FormatJson.Options) ?? throw new JsonException("There is nothing in it.");
		}
		catch (JsonException e)
		{
			_problems.Add($"The file of {what} can't be read. {e.Message}");
			return null;
		}
	}

	[GeneratedRegex(@"\A[a-z][a-zA-Z0-9-]{0,39}\z")]
	private static partial Regex Name();
}
