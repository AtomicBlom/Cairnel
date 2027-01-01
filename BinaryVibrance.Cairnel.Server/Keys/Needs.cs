namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>What a caller has to be allowed to use a route. Any one of several will do.</summary>
internal sealed record Needs(May Any);
