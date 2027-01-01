using System.Diagnostics;
using BinaryVibrance.Cairnel.Tools;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>A Git repository with nothing in it, to try things in.</summary>
internal sealed class Repository : IDisposable
{
	private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("cairnel-");

	public Checkout Checkout => new(_folder.FullName);

	public Repository() => Git("init", "-q");

	public void Write(string name, string text)
	{
		var path = Path.Combine(_folder.FullName, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	public void Commit(string title)
	{
		Git("add", "--all");
		Git("-c", "user.name=Snail", "-c", "user.email=snail@example.com", "-c", "commit.gpgsign=false", "commit", "-q", "--allow-empty", "-m", title);
	}

	public string Git(params string[] arguments)
	{
		using var git = Process.Start(new ProcessStartInfo("git", ["-C", _folder.FullName, .. arguments]) { RedirectStandardOutput = true })!;
		var said = git.StandardOutput.ReadToEnd();
		git.WaitForExit();
		git.ExitCode.ShouldBe(0);
		return said;
	}

	public void Dispose()
	{
		// Git makes its own files read-only, and those can't be deleted on Windows
		foreach (var file in _folder.EnumerateFiles("*", SearchOption.AllDirectories))
			file.IsReadOnly = false;
		_folder.Delete(recursive: true);
	}
}
