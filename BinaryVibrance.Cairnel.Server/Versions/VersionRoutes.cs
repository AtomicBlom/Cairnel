using System.Text.Json;
using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Versions;

/// <summary>What can be asked about versions: whoever makes one uploads the files that the server hasn't got, and then the version.</summary>
internal static class VersionRoutes
{
	private const long MostOfVersion = 4 << 20;

	public static void MapVersions(this RouteGroupBuilder game)
	{
		var versions = game.MapGroup("/versions");
		versions.MapGet("", static (Visitor visitor) => Results.Json(visitor.Game.Versions.All())).Needs(May.Describe | May.Read);
		versions.MapGet("/{name}", static (Visitor visitor, string name) => visitor.Game.Versions.Read(name) is { } version ? Results.Json(version) : Results.NotFound()).Needs(May.Describe | May.Read);
		versions.MapPut("/{name}", static (Visitor visitor, string name, JsonElement? said) => (said is { ValueKind: not JsonValueKind.Undefined } version ? visitor.Game.Versions.Add(name, version) : (Put.Unsound, ["There is nothing in it."])) switch
		{
			(Put.New, _) => Results.StatusCode(StatusCodes.Status201Created),
			(Put.Same, _) => Results.Ok(),
			(Put.Other, _) => Results.Conflict(),
			(Put.Full, _) => Answers.NoRoom,
			var (_, problems) => Answers.Problems(problems),
		}).Needs(May.Describe).WithMetadata(new SizeLimit(MostOfVersion));
		versions.MapDelete("/{name}", static (Visitor visitor, string name) => visitor.Game.Versions.Delete(name) ? Results.NoContent() : Results.NotFound()).Needs(May.Describe);

		var files = game.MapGroup("/files");
		files.MapPost("/missing", static (Visitor visitor, string[] hashes) => Results.Json(hashes.Distinct().Where(hash => !visitor.Game.Files.Has(hash)))).Needs(May.Describe);
		files.MapPut("/{hash}", static async (HttpContext context, Visitor visitor, string hash) =>
		{
			if (context.Request.ContentLength is not { } length)
				return Results.StatusCode(StatusCodes.Status411LengthRequired);
			if (length > FileStore.MostOfOne)
				return Answers.TooMuch;
			if (!visitor.Game.Files.HasRoomFor(length))
				return Answers.NoRoom;
			return await visitor.Game.Files.Keep(hash, context.Request.Body, () => visitor.Still(May.Describe), context.RequestAborted) switch
			{
				true => Results.StatusCode(StatusCodes.Status201Created),
				false => Answers.Problems("That isn't the SHA-256 of what is in it, in small letters."),
				null => Results.Unauthorized(),
			};
		}).Needs(May.Describe).TakesUploads(FileStore.MostOfOne);
		files.MapGet("/{hash}", static (Visitor visitor, string hash) => visitor.Game.Files.Open(hash) is { } file ? Results.Stream(file, "application/json") : Results.NotFound()).Needs(May.Describe | May.Read);
	}
}
