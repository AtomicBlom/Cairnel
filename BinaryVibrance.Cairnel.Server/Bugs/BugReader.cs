using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace BinaryVibrance.Cairnel.Server.Bugs;

/// <summary>Reads what comes with files: a form, with what it says first, as JSON, and then the files.</summary>
internal static class BugReader
{
	private const int LongestSaid = 128 << 10;
	private const int MostFiles = 8;
	private const int LongestName = 80;

	/// <param name="name">What the part is called that says it.</param>
	/// <param name="folder">Where to put the files, called 1, 2 and so on.</param>
	/// <param name="most">The most that one of the files may come to.</param>
	/// <returns>What came, or null if it isn't what it has to be.</returns>
	public static async Task<(T Said, IReadOnlyList<BugFile> Files)?> Read<T>(HttpRequest request, string name, string folder, long most, CancellationToken cancelled) where T : class
	{
		if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) || !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase)
			|| HeaderUtilities.RemoveQuotes(type.Boundary).Value is not { Length: > 0 and <= 100 } boundary)
			return null;
		var form = new MultipartReader(boundary, request.Body);
		if (await form.ReadNextSectionAsync(cancelled) is not { } first || first.GetContentDispositionHeader()?.Name.Value?.Trim('"') != name || await SaidIn<T>(first, cancelled) is not { } said)
			return null;
		var files = new List<BugFile>();
		while (await form.ReadNextSectionAsync(cancelled) is { } part)
		{
			if (files.Count == MostFiles || await Incoming.Write(part.Body, Path.Combine(folder, $"{files.Count + 1}"), most, cancelled) is not var (hash, length))
				return null;
			files.Add(new BugFile(NameOf(part), hash, length));
		}
		return (said, files);
	}

	private static async Task<T?> SaidIn<T>(MultipartSection part, CancellationToken cancelled) where T : class
	{
		var said = new byte[LongestSaid];
		var length = await part.Body.ReadAtLeastAsync(said, said.Length, throwOnEndOfStream: false, cancelled);
		try
		{
			return length == said.Length ? null : JsonSerializer.Deserialize<T>(said.AsSpan(0, length), FormatJson.Options);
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
