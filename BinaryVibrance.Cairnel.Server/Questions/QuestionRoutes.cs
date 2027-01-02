using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Talks;

namespace BinaryVibrance.Cairnel.Server.Questions;

/// <summary>What can be asked about questions. Programs ask and suggest, and only whoever runs the game settles them.</summary>
internal static class QuestionRoutes
{
	private const string Unsound = "It has to have a title and say what is known about it, and the rest as the documentation says.";

	public static void MapQuestions(this RouteGroupBuilder game)
	{
		var questions = game.MapGroup("/questions");
		new TalkRoutes<int, Question>(static game => game.Questions, static game => game.ReadQuestions, static (news, number) => news.TellOfQuestion(number)).Map(questions, "/{topic:int}");
		questions.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Questions.All().Select(static one => one.Short))).Needs(May.Read);
		questions.MapGet("/{number:int}", static (Visitor visitor, int number) => visitor.Game.Questions.Find(number) is { } question ? Results.Json(question) : Results.NotFound()).Needs(May.Read);
		questions.MapPost("", static (Visitor visitor, QuestionChange what) =>
			!what.IsSound || what.Title is null || string.IsNullOrWhiteSpace(what.Text) ? Answers.Problems(Unsound)
			: !visitor.Game.Questions.MakeRoom(what.Length, visitor.Decides) ? Answers.NoRoom
			: Changed(visitor, visitor.Game.Pieces.Change(null, what, () => visitor.Game.Questions.Ask(what, visitor.Person?.Name)), StatusCodes.Status201Created)).Needs(May.Suggest);
		questions.MapPatch("/{number:int}", static (Visitor visitor, int number, QuestionChange what) =>
			!what.IsSound || what.As is not null || (what.Text is { } text && string.IsNullOrWhiteSpace(text)) ? Answers.Problems(Unsound)
			: !visitor.Game.Questions.MakeRoom(what.Length, visitor.Decides) ? Answers.NoRoom
			: Changed(visitor, visitor.Game.Pieces.Change(number, what, () => visitor.Game.Questions.Change(number, what, visitor.Person?.Name)))).Needs(May.Suggest);
		questions.MapPut("/{number:int}/closed", static (Visitor visitor, int number, Remark why) =>
			!why.IsSound ? Answers.Problems("It has to say why there is nothing to settle about it.")
			: Changed(visitor, visitor.Game.Questions.Close(number, visitor.Person?.Name, why.Text))).Needs(May.Suggest);
		questions.MapDelete("/{number:int}/closed", static (Visitor visitor, int number) => Changed(visitor, (visitor.Game.Questions.Open(number), null))).Needs(May.Suggest);
		questions.MapDelete("/{number:int}", static (Visitor visitor, int number) =>
		{
			if (visitor.Game.Questions.Delete(number) is not { } isGone)
				return Results.NotFound();
			if (!isGone)
				return Answers.Refuse("Something was decided by it, and that is never gone.");
			visitor.Game.News.TellOfQuestion(number);
			return Results.NoContent();
		}).Needs(May.Delete);
	}

	/// <param name="what">It as it is now, or why it isn't any different, or neither if it isn't there.</param>
	private static IResult Changed(Visitor visitor, (Question? Question, string? Problem) what, int status = StatusCodes.Status200OK)
	{
		if (what.Question is not { } question)
			return what.Problem is { } problem ? Answers.Refuse(problem) : Results.NotFound();
		visitor.Game.News.TellOfQuestion(question.Number);
		return Results.Json(question, statusCode: status);
	}
}
