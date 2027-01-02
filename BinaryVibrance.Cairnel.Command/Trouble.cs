namespace BinaryVibrance.Cairnel.Command;

/// <summary>Something that whoever gave the command can do something about. It is said as it is, and nothing else.</summary>
internal sealed class Trouble(string message) : Exception(message);
