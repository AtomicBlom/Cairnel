using System.Text.Json;

namespace BinaryVibrance.Cairnel.Server.Talks;

/// <summary>Where all there is of one sort that is talked about is kept.</summary>
/// <typeparam name="TId">What each of them goes by.</typeparam>
/// <typeparam name="T">What they are.</typeparam>
internal interface ITopics<in TId, T> where T : class, ITopic<T>
{
	T? Find(TId id);

	/// <summary>Have one be another, with nothing else happening to it in between.</summary>
	/// <param name="change">Makes the other, or null to leave it as it is.</param>
	/// <returns>It as it is now, or null if there is none or it was left as it is.</returns>
	T? Change(TId id, Func<T, T?> change);

	/// <summary>Whether somebody has to sign in to say what becomes of it, and no key does.</summary>
	/// <param name="by">Who wants to, or null if they haven't signed in.</param>
	bool NeedsSomebody(T topic, string? by);

	/// <summary>
	/// What version a suggestion is that is made, or made another. An answer goes for what somebody saw, so no two that were ever there under the same id
	/// and the same number have the same.
	/// </summary>
	/// <param name="was">What it is so far, or 0 for a new one.</param>
	int NextVersion(int was);

	/// <summary>Why what a message answers can't be done any more, though it is still what was suggested, or null if it can.</summary>
	string? Objection(T topic, Message message) => null;

	/// <summary>Why a suggestion has to stay as it is, with what was said to it, or null if it can be changed, answered and taken back.</summary>
	string? Kept(T topic, int suggestion) => null;

	/// <summary>Whether somebody wrote those words in it, so that they can be quoted.</summary>
	bool Says(T topic, string words) => false;

	/// <summary>Have a suggestion be as it is kept, with what a yes to it would change in what is settled.</summary>
	/// <param name="what">What was sent.</param>
	/// <returns>It, or why it can't be suggested.</returns>
	(Suggestion? Suggestion, string? Problem) Shape(Suggestion suggestion, Suggesting what) => what is { Settles: null, OtherSettles: null } ? (suggestion, null) : (null, "Only what is suggested about a question changes what is settled.");

	/// <summary>Take the last word back.</summary>
	/// <param name="from">Whose word it has to be, as in <see cref="Message.From"/>.</param>
	/// <returns>It without that, or null if somebody has said, suggested or done something since, or it isn't theirs.</returns>
	T? TakeBack(T topic, string id, string from);

	/// <summary>Make room for something more to be written of one. Those that are done with make way for it.</summary>
	/// <returns>Whether there is room.</returns>
	bool MakeRoom(long length, bool isOwners);

	/// <summary>Keep something with one that the server never looks into, in the place of what was called that before.</summary>
	/// <param name="name">Made up here, and never by whoever sends it.</param>
	/// <param name="contents">Null to have none any more.</param>
	void Keep(TId id, string name, JsonElement? contents);

	/// <returns>What was kept under that name, or null if nothing was.</returns>
	JsonElement? Open(TId id, string name);
}
