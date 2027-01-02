using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Groups;
using Work = BinaryVibrance.Cairnel.Server.Pieces.Piece;
using BinaryVibrance.Cairnel.Server.Pieces;
using BinaryVibrance.Cairnel.Server.Settled;

namespace BinaryVibrance.Cairnel.Server.Logs;

/// <summary>One line of the log, as it is sent out: what became of a piece of work, what was decided, or what somebody wrote.</summary>
/// <param name="Text">What somebody wrote, why something was sent back, or what was decided.</param>
/// <param name="Who">Who it is from, as far as that is known.</param>
/// <param name="IsPerson">Whether they had signed in, and are who they say.</param>
/// <param name="IsOwners">Whether they run the game.</param>
/// <param name="Id">What it goes by, if somebody wrote it.</param>
/// <param name="Decision">The number of the decision, if it is one.</param>
/// <param name="Commit">The commit that it is in from then on.</param>
/// <param name="Computer">The computer that it came about on.</param>
/// <param name="Plans">The plans that it has to do with.</param>
/// <param name="ReadBy">Who has read it.</param>
/// <param name="Left">The pieces whose builder hasn't.</param>
/// <param name="IsOver">Whether it has done all that it was for.</param>
internal sealed record LogLine(
	DateTime At, LogLine.Sort Is, string? Piece = null, string? Text = null, string? Who = null, bool IsPerson = false, bool IsOwners = false, int? Id = null, int? Decision = null, string? Commit = null, string? Computer = null,
	IReadOnlyList<string>? Plans = null, IReadOnlyList<LogLine.Reader>? ReadBy = null, IReadOnlyList<string>? Left = null, bool? IsOver = null)
{
	/// <summary>All of the log, the newest first.</summary>
	public static IEnumerable<LogLine> All(Game game)
	{
		var (board, standing) = (game.Pieces, game.Pieces.Stand());
		return standing.All.SelectMany(OfPiece).Concat(game.Settled.Decisions().Select(OfDecision)).Concat(OfEntries()).OrderByDescending(static line => line.At);

		IEnumerable<LogLine> OfEntries()
		{
			var unread = board.UnreadIn(standing);
			var read = game.Log.Glances().Where(static one => one.Id.Length > 0).ToLookup(static one => one.Id);
			foreach (var entry in game.Log.All())
			{
				var left = PieceBoard.LeftOf(entry, unread).ToList();
				yield return new LogLine(entry.When, Enum.Parse<Sort>($"{entry.Is}"), entry.Piece, entry.Text, entry.By ?? entry.As, entry.By is not null, entry.IsOwners, entry.Id,
					Computer: entry.By is null && entry.As?.LastIndexOf(" on ", StringComparison.Ordinal) is { } at and > 0 ? entry.As[(at + 4)..] : null,
					Plans: entry.Piece is null ? null : PlansOf(standing.Find(entry.Piece)?.Parts ?? []),
					ReadBy: read[$"{entry.Id}"].Select(static one => new Reader(one.Piece, one.By, one.When)).ToList() is { Count: > 0 } readers ? readers : null,
					Left: left.Count > 0 ? left : null, IsOver: board.IsOver(entry, standing, unread));
			}
		}
	}

	private static IEnumerable<LogLine> OfPiece(Work piece)
	{
		var (plans, last, on) = (PlansOf(piece.Parts), "", (string?)null);
		foreach (var step in piece.Group.Steps ?? [])
		{
			var word = Work.WordOf(step.State);
			var its = new Work(new SharedGroup(piece.Name, 0, $"State: {step.State}"));
			on = its.Computer ?? on;
			var line = new LogLine(step.When, Sort.Taken, piece.Name, Who: step.By ?? its.Builder, IsPerson: step.By is not null, Computer: on, Plans: plans);
			if (word is "taken")
				yield return line;
			else if (word is "fixed")
				yield return line with { Is = Sort.In, Commit = step.State["fixed".Length..].Trim() is var rest && rest.StartsWith("in ", StringComparison.OrdinalIgnoreCase) ? rest[3..].Trim() : null };
			else if (word is "ready" && last is "fixed" or "taken")
				yield return line with { Is = last is "fixed" ? Sort.Back : Sort.GivenUp, Text = step.Why };
			else if (word is "closed")
				yield return line with { Is = last is "fixed" ? Sort.Checked : Sort.Closed, Text = step.Why };
			last = word;
		}
	}

	private static LogLine OfDecision(Decision decision) => new(decision.When, Sort.Agreed, Text: decision.Title, Who: decision.By, IsPerson: decision.By is not null, IsOwners: true, Decision: decision.Number, Plans: PlansOf(decision.Pages.Select(static edit => edit.Name)));

	private static IReadOnlyList<string>? PlansOf(IEnumerable<string> pages) => pages.Where(SettledPage.IsPart).Select(static name => name.Split('/')[0]).Distinct().ToList() is { Count: > 0 } plans ? plans : null;

	/// <param name="By">What they call themselves.</param>
	internal sealed record Reader(string Piece, string? By, DateTime At);

	internal enum Sort
	{
		/// <summary>Somebody began on a piece of work.</summary>
		Taken,

		/// <summary>It is in the game's own repository.</summary>
		In,

		/// <summary>Somebody looked at it in the game, and it is done with.</summary>
		Checked,

		/// <summary>It isn't right yet.</summary>
		Back,

		/// <summary>Whoever had begun on it has given it back.</summary>
		GivenUp,

		/// <summary>There was nothing to do about it.</summary>
		Closed,

		/// <summary>Whoever runs the game said yes to something.</summary>
		Agreed,

		/// <summary>Somebody wrote something for whoever builds one piece.</summary>
		Piece,

		/// <summary>Somebody wrote something for everybody who builds something at that moment.</summary>
		News,

		/// <summary>Somebody wrote something that goes for everybody until it is taken back.</summary>
		Now,

		/// <summary>The same, and only fixes are given out until then.</summary>
		OnlyFixes,
	}
}
