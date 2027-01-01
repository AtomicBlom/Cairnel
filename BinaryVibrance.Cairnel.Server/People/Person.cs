namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>Somebody who may sign in.</summary>
/// <param name="Id">Their number at GitHub.</param>
/// <param name="Name">What they were called there when they last signed in, or were invited.</param>
/// <param name="Invitation">Which invitation they have. Having signed in with an earlier one doesn't count any more.</param>
/// <param name="IsOwner">Whether the server is theirs, and they may do all that the owner's key does.</param>
/// <param name="AddsGames">Whether they may register games of their own.</param>
/// <param name="LastIn">When they last signed in, or null if they never have.</param>
public sealed record Person(long Id, string Name, int Invitation, bool IsOwner = false, bool AddsGames = false, DateTime? LastIn = null);
