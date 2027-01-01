using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Reads a bug report as a game sends it: a form, with what it says first, as JSON called <c>bug</c>, and then its files.</summary>
internal static class BugReader
{
	private const int LongestSaid = 128 << 10;
	private const int MostFiles = 8;
	private const int LongestName = 80;

	/// <param name="folder">Where to put the files, called 1, 2 and so on.</param>
	/// <returns>What came, or null if no game would send that.</returns>
	public static async Task<(Bug Bug, IReadOnlyList<BugFile> Files)?> Read(HttpRequest request, string folder, CancellationToken cancelled)
	{
		if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) || !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase)
			|| HeaderUtilities.RemoveQuotes(type.Boundary).Value is not { Length: > 0 and <= 100 } boundary)
			return null;
		var form = new MultipartReader(boundary, request.Body);
		if (await form.ReadNextSectionAsync(cancelled) is not { } first || first.GetContentDispositionHeader()?.Name.Value?.Trim('"') != "bug" || await Said(first, cancelled) is not { IsSound: true } bug)
			return null;
		var files = new List<BugFile>();
		while (await form.ReadNextSectionAsync(cancelled) is { } part)
		{
			if (files.Count == MostFiles || await Incoming.Write(part.Body, Path.Combine(folder, $"{files.Count + 1}"), BugStore.MostOfOne, cancelled) is not var (hash, length))
				return null;
			files.Add(new BugFile(NameOf(part), hash, length));
		}
		return (bug, files);
	}

	private static async Task<Bug?> Said(MultipartSection part, CancellationToken cancelled)
	{
		var said = new byte[LongestSaid];
		var length = await part.Body.ReadAtLeastAsync(said, said.Length, throwOnEndOfStream: false, cancelled);
		try
		{
			return length == said.Length ? null : JsonSerializer.Deserialize<Bug>(said.AsSpan(0, length), FormatJson.Options);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	/// <summary>What a file was called, with nothing left in it that could mean something to anybody.</summary>
	private static string NameOf(MultipartSection part)
	{
		var said = part.GetContentDispositionHeader()?.FileName.Value ?? "";
		var name = string.Concat(said.Where(static letter => char.IsAsciiLetterOrDigit(letter) || letter is '.' or '-' or '_')).TrimStart('.');
		return name.Length == 0 ? "file" : name[..Math.Min(name.Length, LongestName)];
	}
}
