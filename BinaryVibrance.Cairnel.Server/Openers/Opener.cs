using System.Text.RegularExpressions;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Openers;

/// <summary>A program on somebody's own computer, or a page, that shows suggestions of one kind in its own way.</summary>
/// <param name="Kind">What the suggestions say that their contents are.</param>
/// <param name="Title">What it is called.</param>
/// <param name="Link">What opens it, with <c>{report}</c> and <c>{suggestion}</c> where their numbers go.</param>
public sealed partial record Opener(string Kind, string Title, string Link)
{
	private const int LongestLink = 300;
	private const string Report = "{report}";
	private const string Suggestion = "{suggestion}";

	// What a browser does something with by itself. Nobody who looks at a bug report is to have a script run, or a file of theirs be opened
	private static readonly string[] OfBrowsers = ["about", "blob", "data", "file", "filesystem", "ftp", "http", "javascript", "vbscript", "view-source", "ws", "wss"];

	/// <summary>Why it can't be taken as it is, or null if it can.</summary>
	internal string? WhatIsWrong =>
		Kind is null || !Saying.IsName(Kind) ? "It has to say which kind of suggestion it opens, in at most 40 letters."
		: Title is null || !Saying.IsName(Title) ? "The program needs a name, of at most 40 letters."
		: Link is not { Length: <= LongestLink } || Written().Match(Link) is not { Success: true } link || OfBrowsers.Contains(link.Groups["scheme"].Value) ? "A link begins with https:// or with a word that opens a program of your own, such as map-maker://, and has no spaces in it."
		: !Link.Contains(Report) ? $"The link has to have {Report} in it, where the number of the report goes."
		: Link.Replace(Report, "").Replace(Suggestion, "").AsSpan().ContainsAny('{', '}') ? $"A link can only have {Report} and {Suggestion} in it."
		: !Uri.TryCreate(Link.Replace(Report, "1").Replace(Suggestion, "1"), UriKind.Absolute, out var uri) || (uri.Scheme == Uri.UriSchemeHttps && uri.Host.Length == 0) ? "That isn't a link."
		: null;

	[GeneratedRegex(@"\A(?<scheme>[a-z][a-z0-9+.-]*):[!-~]+\z")]
	private static partial Regex Written();
}
