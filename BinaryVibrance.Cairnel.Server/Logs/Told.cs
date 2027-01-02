namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>Something that whoever builds a piece of work has to read before they can say that it is done.</summary>
/// <param name="Id">What it goes by, so that somebody can say that they have read it.</param>
/// <param name="Who">Who it is from, if it was written by somebody.</param>
/// <param name="IsPerson">Whether they had signed in, and are who they say.</param>
/// <param name="IsOwners">Whether they run the game. What anybody else says gives leave for nothing.</param>
internal sealed record Told(string Id, Told.Sort Is, DateTime At, string Text, string? Who = null, bool IsPerson = false, bool IsOwners = false)
{
	internal static Told Of(Entry entry) => new($"{entry.Id}", entry.Is switch
	{
		Entry.Sort.Piece => Sort.Piece,
		Entry.Sort.News => Sort.News,
		Entry.Sort.Now => Sort.Now,
		_ => Sort.OnlyFixes,
	}, entry.When, entry.Text, entry.By ?? entry.As, entry.By is not null, entry.IsOwners);

	internal enum Sort
	{
		/// <summary>It is about the piece that they build.</summary>
		Piece,

		/// <summary>Everybody who builds something is to know of it.</summary>
		News,

		/// <summary>It goes for everybody until somebody takes it back.</summary>
		Now,

		/// <summary>Nothing but a fix is to go in until somebody takes that back.</summary>
		OnlyFixes,

		/// <summary>What they build was changed by a yes since they began.</summary>
		Changed,

		/// <summary>Something that it comes after is in, or was sent back.</summary>
		First,
	}
}
