using BinaryVibrance.Cairnel.Server.Versions.Fields;

namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>Something that a game records.</summary>
/// <param name="Means">Raised when the same event starts to mean something else, so that the two aren't added up.</param>
public sealed record EventKind(IReadOnlyDictionary<string, Field>? Fields = null, int Means = 1);
