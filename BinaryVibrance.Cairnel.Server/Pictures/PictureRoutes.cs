using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Pictures;

/// <summary>What can be asked about pictures. Whoever may suggest something may show what they mean.</summary>
internal static class PictureRoutes
{
	public static void MapPictures(this RouteGroupBuilder game)
	{
		game.MapGet("/pictures/{hash}", static (Visitor visitor, string hash) => visitor.Game.Pictures.Open(hash) is var (contents, type) ? Results.Stream(contents, type) : Results.NotFound()).Needs(May.Read);
		game.MapPut("/pictures/{hash}", static async (HttpContext context, Visitor visitor, string hash) =>
			context.Request.ContentLength is not { } length ? Results.StatusCode(StatusCodes.Status411LengthRequired)
			: length > PictureStore.MostOfOne ? Answers.TooMuch
			: await visitor.Game.Pictures.Keep(hash, length, context.Request.Body, () => visitor.Still(May.Suggest), context.RequestAborted) switch
			{
				PictureStore.Taken.Yes => Results.StatusCode(StatusCodes.Status201Created),
				PictureStore.Taken.NoRoom => Answers.NoRoom,
				PictureStore.Taken.Unwelcome => Results.Unauthorized(),
				_ => Answers.Problems("It has to be a PNG, a JPEG or a WebP, sent under its own SHA-256 in small letters."),
			}).Needs(May.Suggest).TakesUploads(PictureStore.MostOfOne);
	}
}
