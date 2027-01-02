using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>
/// The pictures in what somebody has written. In a file on this computer one is where it is beside that, and on the server it goes by the hash of what is in
/// it, so that a text shows the same wherever it goes.
/// </summary>
internal static partial class Pictures
{
	/// <summary>What a file says, in Markdown, once the pictures that it shows were sent along.</summary>
	public static async Task<string> Read(Server server, string path) =>
		File.Exists(path) ? await Send(server, (await File.ReadAllTextAsync(path)).ReplaceLineEndings("\n").Trim(), Path.GetDirectoryName(path)!) : throw new Trouble($"There is no {path}.");

	/// <summary>The same for a page of what is settled, or a part of a plan.</summary>
	public static async Task<PageFile> ReadPage(Server server, string path)
	{
		var page = PageFile.Read(path);
		return page with { Text = await Send(server, page.Text, Path.GetDirectoryName(path)!) };
	}
	/// <summary>The same for a group.</summary>
	public static async Task<GroupFile> ReadGroup(Server server, string path)
	{
		var group = GroupFile.Read(path);
		return group with { Text = await Send(server, group.Text, Path.GetDirectoryName(path)!) };
	}

	/// <summary>Send along the pictures that a text shows, and have it name them as the server does.</summary>
	/// <param name="folder">The folder of the file that it is from.</param>
	/// <remarks>
	/// Some of the text may be what a stranger wrote. So nothing is even looked for outside that folder: a path can name another computer, which would be told who asks.
	/// </remarks>
	public static async Task<string> Send(Server server, string text, string folder)
	{
		var (made, from) = (new List<string>(), 0);
		foreach (var found in Shown().Matches(text).Where(static match => match.Groups["to"].Success && !Elsewhere().IsMatch(match.Groups["to"].Value)))
		{
			var path = Path.GetFullPath(Uri.UnescapeDataString(found.Groups["to"].Value), folder);
			if (!path.StartsWith($"{Path.TrimEndingDirectorySeparator(folder)}{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
				throw new Trouble($"{found.Groups["to"].Value} can't be shown, as it isn't beside the text or in a folder there. Put the picture there first.");
			if (!File.Exists(path))
				throw new Trouble($"There is no {path}, which the text shows a picture from.");
			made.Add(text[from..found.Index]);
			made.Add(await Send(server, found.Groups["name"].Value, new FileInfo(path)));
			from = found.Index + found.Length;
		}
		return $"{string.Concat(made)}{text.AsSpan(from)}";
	}

	/// <summary>Have the server keep a picture from a file.</summary>
	/// <param name="name">What it shows.</param>
	/// <returns>What shows it in a text.</returns>
	public static async Task<string> Send(Server server, string name, FileInfo file)
	{
		if (!file.Exists)
			throw new Trouble($"There is no {file.FullName}.");
		var picture = await File.ReadAllBytesAsync(file.FullName);
		var hash = Convert.ToHexStringLower(SHA256.HashData(picture));
		try
		{
			await server.Put(hash, picture);
		}
		catch (Trouble e)
		{
			throw new Trouble($"{file.FullName} can't be shown: {e.Message}");
		}
		return $"![{name.Replace('[', '(').Replace(']', ')')}](picture:{hash})";
	}

	/// <summary>A text as it can be read where the pictures aren't: with what each shows, and where it can be seen.</summary>
	public static string Named(string text) => Kept().Replace(text, static match => match.Groups[1].Value is { Length: > 0 } name ? $"*(A picture, on the server: {name})*" : "*(A picture, on the server)*");

	// What is in code shows nothing, and code in a line ends with the paragraph
	[GeneratedRegex("""^[ \t]*(?<fence>`{3,}|~{3,}).*?(?:^[ \t]*\k<fence>|\z)|(?<tick>`+)(?!`)(?:(?!\n[ \t]*\n).)*?(?<!`)\k<tick>(?!`)|!\[(?<name>[^\[\]]*)\]\(\s*(?:<(?<to>[^<>\n]+)>|(?<to>[^\s()<>]+))\s*\)""", RegexOptions.CultureInvariant | RegexOptions.Multiline | RegexOptions.Singleline)]
	private static partial Regex Shown();

	// On the web, or on the server already
	[GeneratedRegex("^[a-z][a-z0-9+.-]+:", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
	private static partial Regex Elsewhere();

	[GeneratedRegex(@"!\[([^\[\]]*)\]\(picture:[0-9a-f]{64}\)", RegexOptions.CultureInvariant)]
	private static partial Regex Kept();
}
