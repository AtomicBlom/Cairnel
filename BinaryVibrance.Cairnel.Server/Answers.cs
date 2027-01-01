using Microsoft.AspNetCore.Cors.Infrastructure;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>What goes with every answer.</summary>
internal static class Answers
{
	private const string Anywhere = "anywhere";

	/// <summary>Nothing that a player sent is taken for a page, shown in somebody else's, or kept by what it passes on its way.</summary>
	public static void UseSafeAnswers(this WebApplication app) => app.Use(static (context, next) =>
	{
		var headers = context.Response.Headers;
		headers.XContentTypeOptions = "nosniff";
		headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
		headers["Cross-Origin-Resource-Policy"] = "same-origin";
		headers["Referrer-Policy"] = "no-referrer";
		headers.CacheControl = "no-store";
		return next(context);
	});

	/// <summary>A game in a browser is a page from somewhere else. It may send, as its key lets it, and nothing more.</summary>
	public static void AddGamesInBrowsers(this IServiceCollection services) => services.AddCors(static cors =>
		cors.AddPolicy(Anywhere, static (CorsPolicyBuilder policy) => policy.AllowAnyOrigin().WithHeaders("Authorization", "Content-Type").WithMethods("POST", "PUT").SetPreflightMaxAge(TimeSpan.FromHours(1))));

	public static RouteHandlerBuilder FromBrowsers(this RouteHandlerBuilder route) => route.RequireCors(Anywhere);

	/// <summary>It can't be taken as it is, and this is why.</summary>
	public static IResult Problems(params IReadOnlyList<string> problems) => Results.Json(new { problems }, statusCode: StatusCodes.Status400BadRequest);

	public static IResult NoRoom { get; } = Results.StatusCode(StatusCodes.Status507InsufficientStorage);

	public static IResult TooMuch { get; } = Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
}
