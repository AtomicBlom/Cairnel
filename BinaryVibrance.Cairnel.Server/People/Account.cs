namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Who somebody is at GitHub.</summary>
/// <param name="Id">Their number. It stays theirs, and is never given to anybody else, which a name can be.</param>
/// <param name="Name">What they are called there now.</param>
public sealed record Account(long Id, string Name);
