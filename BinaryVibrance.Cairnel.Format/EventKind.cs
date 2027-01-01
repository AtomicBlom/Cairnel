using BinaryVibrance.Cairnel.Format.Fields;

namespace BinaryVibrance.Cairnel.Format;

/// <summary>Something that a game records.</summary>
/// <param name="Means">Raised when the same event starts to mean something else, so that the two aren't added up.</param>
/// <param name="Say">
/// How to put it in a list of what happened in a session, such as <c>Died of {of}</c>, with fields of the event in brackets.
/// Without that it isn't in that list.
/// </param>
public sealed record EventKind(IReadOnlyDictionary<string, Field>? Fields = null, int Means = 1, string? Say = null);
