namespace BinaryVibrance.Cairnel.Server.Pieces;

/// <summary>How a piece of work that isn't in yet is sent out.</summary>
/// <param name="Waits">All that keeps anybody from beginning on it, or nothing if it is being built.</param>
/// <param name="Holds">How many others can't be begun before it is in.</param>
/// <param name="Built">Who builds it, if somebody does.</param>
internal sealed record SeenPiece(
	string Name, string State, IReadOnlyList<string>? Parts, IReadOnlyList<string>? After, IReadOnlyList<string>? Needs, IReadOnlyList<string>? Alone, IReadOnlyList<Wait>? Waits, int Holds, SeenPiece.Building? Built)
{
	/// <param name="computer">What it would be built on, or null for what it waits for on every computer.</param>
	public static SeenPiece Of(Piece piece, Standing standing, PieceBoard board, string? computer) => new(piece.Name, piece.State, OrNone(piece.Parts), OrNone(piece.After), OrNone(piece.Needs), OrNone(piece.Alone),
		piece.IsTaken || piece.IsIn ? null : OrNone([.. standing.WaitsOf(piece, computer)]), standing.Holds(piece),
		piece.IsTaken ? new Building(piece.Folder, piece.Computer, piece.TakenAt, board.HeardAt(piece), board.Unread(piece, standing).Count()) : null);

	private static IReadOnlyList<T>? OrNone<T>(IReadOnlyList<T> all) => all.Count > 0 ? all : null;

	/// <param name="Folder">Where, as they say themselves.</param>
	/// <param name="Heard">When anything was last heard of them.</param>
	/// <param name="Unread">How much there is in the log that they have to read before they can say that it is done.</param>
	internal sealed record Building(string? Folder, string? Computer, DateTime Since, DateTime Heard, int Unread);
}
