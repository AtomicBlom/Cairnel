namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>What somebody says to one suggestion.</summary>
/// <param name="Suggestion">Its number.</param>
/// <param name="Version">The one that they saw, so that nobody says yes to something that they haven't seen.</param>
/// <param name="Text">How it is to be instead, if they say so in <see cref="Says.Words"/>.</param>
/// <param name="Asked">What they were asked, in short. The server writes that down, as the suggestion may be another one later.</param>
/// <param name="Sealed">How many bytes came along that the server never looks into.</param>
public sealed record Answer(int Suggestion, int Version, Says Says, string? Text = null, string? Asked = null, int Sealed = 0);
