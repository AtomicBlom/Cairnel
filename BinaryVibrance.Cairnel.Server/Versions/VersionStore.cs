using System.Text.Json;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>The versions of a game, each just as it came.</summary>
public sealed partial class VersionStore
{
	private const string Ending = ".json";

	private readonly string _folder;
	private readonly FileStore _files;
	private readonly Lock _lock = new();

	public VersionStore(string folder, FileStore files)
	{
		(_folder, _files) = (folder, files);
		Directory.CreateDirectory(folder);
		Tidy();
	}

	/// <summary>Whether a version can be called that. It is the name of a file as well.</summary>
	public static bool IsName(string name) => Name().IsMatch(name);

	/// <summary>Every version there is, newest first.</summary>
	public IReadOnlyList<KeptVersion> All() => [.. new DirectoryInfo(_folder).EnumerateFiles($"*{Ending}")
		.Select(static file => new KeptVersion(Path.GetFileNameWithoutExtension(file.Name), file.LastWriteTimeUtc)).OrderByDescending(static version => version.Came)];

	/// <summary>A version as it came, or null if there is none of that name.</summary>
	public JsonElement? Read(string name) => IsName(name) && File.Exists(PathOf(name)) ? JsonElement.Parse(File.ReadAllBytes(PathOf(name))) : null;

	/// <summary>A version with what its files say, or null if there is none of that name.</summary>
	public KnownVersion? Find(string name) => Read(name) is { } said ? new VersionReader(_files).Read(said) : null;

	/// <summary>Keep a version.</summary>
	/// <returns>What came of it, and what is wrong with it if something is.</returns>
	public (Put Put, IReadOnlyList<string> Problems) Add(string name, JsonElement said)
	{
		if (!IsName(name))
			return (Put.Unsound, ["A version's name is made of a to z, 0 to 9, dots, hyphens and underscores, begins with a letter or a number, and is at most 80 long."]);
		lock (_lock)
		{
			// What is counted for a version was played on it, so it is never another one later
			if (Read(name) is { } there)
				return (JsonElement.DeepEquals(there, said) ? Put.Same : Put.Other, []);
			var reader = new VersionReader(_files);
			reader.Read(said);
			if (reader.Problems.Count > 0)
				return (Put.Unsound, reader.Problems);
			Json.Write(PathOf(name), said);
			return (Put.New, []);
		}
	}

	/// <summary>Let go of a version. What was played on it stays, and is counted again if it comes back.</summary>
	/// <returns>Whether there was one.</returns>
	public bool Delete(string name)
	{
		lock (_lock)
		{
			if (Read(name) is null)
				return false;
			File.Delete(PathOf(name));
			Tidy();
			return true;
		}
	}

	private void Tidy() => _files.Tidy(All().Select(version => Read(version.Name)?.Deserialize<GameVersion>(Json.Options)).OfType<GameVersion>()
		.SelectMany(static version => version.Maps.Select(static map => map.File).Append(version.Things ?? "")).ToHashSet());

	private string PathOf(string name) => Path.Combine(_folder, $"{name}{Ending}");

	[GeneratedRegex(@"\A[a-z0-9][a-z0-9._-]{0,79}\z")]
	private static partial Regex Name();
}
