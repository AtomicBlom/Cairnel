using System.Diagnostics;
using BinaryVibrance.Cairnel.Format;

namespace BinaryVibrance.Cairnel.Tools;

/// <summary>Where a game is checked out with Git, to name a version after and to say what has changed in it.</summary>
/// <param name="folder">Any folder of it.</param>
public sealed class Checkout(string folder)
{
	private const int Short = 10;

	/// <summary>The commit that it is at.</summary>
	public string Commit => Git("rev-parse", "HEAD");

	/// <summary>
	/// A name for a version that is made of what is there now. That is the commit, and if something has changed since then, a little
	/// more, which is different for every change. What has changed inside a submodule doesn't count, only which commit it is at.
	/// </summary>
	public string VersionName
	{
		get
		{
			var tree = TreeNow();
			return tree == Git("rev-parse", "HEAD^{tree}") ? Commit[..Short] : $"{Commit[..Short]}-{tree[..Short]}";
		}
	}

	/// <summary>Whether what is there came after a commit, or is that one.</summary>
	public bool IsPast(string commit) => Start(null, "merge-base", "--is-ancestor", commit, "HEAD").Code == 0;

	/// <summary>What was committed since another commit, newest first.</summary>
	public IReadOnlyList<Change> ChangesSince(string commit) =>
		[.. Git("log", "--format=%H%x09%s", $"{commit}..HEAD").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(static line => line.Split('\t', 2)).Select(static parts => new Change(parts[0], parts[1]))];

	/// <summary>What Git would call everything that is there, if it were committed.</summary>
	private string TreeNow()
	{
		// In an index of its own, so that nothing is staged
		var index = Path.Combine(Path.GetTempPath(), $"cairnel-{Guid.NewGuid():N}");
		try
		{
			var own = Path.Combine(folder, Git("rev-parse", "--git-path", "index"));
			if (File.Exists(own))
				File.Copy(own, index);
			With(index, "add", "--all", ":/");
			return With(index, "write-tree");
		}
		finally
		{
			File.Delete(index);
		}
	}

	private string Git(params string[] arguments) => With(null, arguments);

	private string With(string? index, params string[] arguments)
	{
		var (code, said, complaint) = Start(index, arguments);
		return code == 0 ? said : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {complaint}");
	}

	/// <param name="index">The index to use in place of the real one.</param>
	private (int Code, string Said, string Complaint) Start(string? index, params string[] arguments)
	{
		var start = new ProcessStartInfo("git", ["-C", folder, .. arguments]) { RedirectStandardOutput = true, RedirectStandardError = true };
		if (index is not null)
			start.Environment["GIT_INDEX_FILE"] = index;
		using var git = Process.Start(start) ?? throw new InvalidOperationException("Git didn't start.");
		// Both at once, as Git waits if nobody reads what it says
		var complaint = git.StandardError.ReadToEndAsync();
		var said = git.StandardOutput.ReadToEnd().Trim();
		git.WaitForExit();
		return (git.ExitCode, said, complaint.Result.Trim());
	}
}
