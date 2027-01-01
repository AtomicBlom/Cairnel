namespace BinaryVibrance.Cairnel.Tools;

/// <summary>A version couldn't be uploaded.</summary>
public sealed class UploadException(IReadOnlyList<string> problems) : Exception(string.Join(Environment.NewLine, problems))
{
	/// <summary>Everything that is in the way.</summary>
	public IReadOnlyList<string> Problems => problems;
}
