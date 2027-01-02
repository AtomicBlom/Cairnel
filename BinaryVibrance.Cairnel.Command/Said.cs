using System.Globalization;

namespace BinaryVibrance.Cairnel.Command;

/// <summary>What was said after the name of the command: words, in turn, and options that may stand anywhere between them.</summary>
internal sealed class Said(IEnumerable<string> words)
{
	private readonly List<string> _words = [.. words];

	public int Left => _words.Count;

	public bool IsNumberNext => _words is [var next, ..] && next.All(char.IsAsciiDigit);

	/// <summary>Whether the next is the name of a part of a plan, as in the-flood/the-dam.</summary>
	public bool IsPartNext => _words is [var next, ..] && next.Split('/') is [{ Length: > 0 } plan, { Length: > 0 } part] && $"{plan}{part}".All(static letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-');

	/// <summary>Take out an option that is there or not.</summary>
	public bool Has(string option) => _words.Remove(option);

	/// <summary>Take out an option with what stands behind it, or null if it isn't there.</summary>
	public string? Option(string option)
	{
		var at = _words.IndexOf(option);
		if (at < 0)
			return null;
		if (at + 1 == _words.Count || _words[at + 1].StartsWith("--", StringComparison.Ordinal))
			throw new Trouble($"Nothing stands behind {option}.");
		var value = _words[at + 1];
		_words.RemoveRange(at, 2);
		return value;
	}

	/// <summary>The same with several, which have commas between them. None of them is an empty list, and no option is null.</summary>
	public List<string>? Options(string option) => Option(option)?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();

	public List<int>? Numbers(string option) => Options(option)?.ConvertAll(Number);

	public string Next(string what)
	{
		if (_words.Count == 0)
			throw new Trouble($"It has to say {what}. `cairnel help` says how.");
		var next = _words[0];
		// A misspelt one would be taken for a word, and quietly do something else
		if (next.StartsWith("--", StringComparison.Ordinal))
			throw new Trouble($"There is no {next} here. `cairnel help` says what there is.");
		_words.RemoveAt(0);
		return next;
	}

	public int NextNumber(string what) => Number(Next(what));

	/// <summary>All that is left, as one.</summary>
	public string Rest()
	{
		List<string> all = [];
		while (_words.Count > 0)
			all.Add(Next("something"));
		return string.Join(' ', all);
	}

	/// <summary>All that stands before an option, which stays.</summary>
	public List<string> Until(string option)
	{
		List<string> all = [];
		while (_words.Count > 0 && _words[0] != option)
			all.Add(Next("something"));
		return all;
	}

	/// <summary>Make sure that all of it was meant.</summary>
	public void End()
	{
		if (_words.Count > 0)
			throw new Trouble($"It doesn't take {_words[0]} here. `cairnel help` says what it does.");
	}

	private static int Number(string word) => int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : throw new Trouble($"{word} is no number.");
}
