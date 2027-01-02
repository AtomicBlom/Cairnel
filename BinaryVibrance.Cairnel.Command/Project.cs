using System.Text.Json;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>What a project says about itself in cairnel.json, which is checked in, so nothing in there is a secret.</summary>
/// <param name="Folder">Where that file is.</param>
/// <param name="Game">What the game is registered as.</param>
/// <param name="Key">The file below the home folder that has the server's address on its first line and a key on its second, if it is somewhere of its own.</param>
/// <param name="Copy">The folder that the copy of what is settled goes in.</param>
internal sealed record Project(string Folder, string Game, string? Key, string Copy)
{
	public const string Name = "cairnel.json";

	/// <summary>The one that a folder is in.</summary>
	public static Project Of(string folder)
	{
		for (var at = new DirectoryInfo(folder); at is not null; at = at.Parent)
			if (Path.Combine(at.FullName, Name) is var file && File.Exists(file))
				return Read(at.FullName, file);
		throw new Trouble($"There is no {Name} here or in any folder above. It says which game this is, such as {{ \"game\": \"snail-post\" }}.");
	}

	private static Project Read(string folder, string file)
	{
		try
		{
			var written = JsonSerializer.Deserialize<Written>(File.ReadAllText(file), Server.Format);
			if (written?.Game is not { Length: > 0 } game || !game.All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-'))
				throw new Trouble($"{file} has to say what the game is registered as, such as {{ \"game\": \"snail-post\" }}.");
			return new Project(folder, game, written.Key, Path.GetFullPath(written.Copy ?? "docs/settled", folder));
		}
		catch (JsonException e)
		{
			throw new Trouble($"{file} can't be read: {e.Message}");
		}
	}

	private sealed record Written(string? Game, string? Key, string? Copy);
}
