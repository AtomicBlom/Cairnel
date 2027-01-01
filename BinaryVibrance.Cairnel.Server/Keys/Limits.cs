using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>How much may be asked of the server, by strangers above all.</summary>
internal static class Limits
{
	/// <summary>How long anything that is sent may take, on top of what it needs on a slow line.</summary>
	public static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

	private const string Uploads = "uploads";
	private const string Invitations = "invitations";
	private const int MostUploadsAtOnce = 4;
	private const int MostInvitationsInHour = 30;
	private const int MostInMinute = 60;
	private const int MostWorkInMinute = 3000;
	private const int SlowestInSecond = 32 << 10;

	public static void AddLimits(this IServiceCollection services) => services.AddRateLimiter(static limits =>
	{
		limits.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
		// A wrong key counts against whoever tries it, so that it can't be guessed at. The one in the game is no secret
		limits.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(static context => Visitor.Of(context) is { IsStranger: false } visitor
			? PerMinute(visitor.Name, MostWorkInMinute)
			: PerMinute(Callers.AddressOf(context), MostInMinute));
		// Each has places of their own, so that nobody takes up those of the others
		limits.AddPolicy(Uploads, static context => RateLimitPartition.GetConcurrencyLimiter(Visitor.Of(context) is { IsStranger: false } visitor ? visitor.Name : Callers.AddressOf(context),
			static _ => new ConcurrencyLimiterOptions { PermitLimit = MostUploadsAtOnce }));
		// GitHub is asked for each, and it only answers a server so often
		limits.AddPolicy(Invitations, static context => RateLimitPartition.GetFixedWindowLimiter(Visitor.Of(context).Name, static _ => new FixedWindowRateLimiterOptions { PermitLimit = MostInvitationsInHour, Window = TimeSpan.FromHours(1) }));
	});

	/// <summary>Hang up on whoever goes quiet halfway through what they send, as they would take up a place for as long as they liked.</summary>
	public static void UsePatience(this WebApplication app, TimeSpan patience) => app.Use(async (context, next) =>
	{
		if (context.Features.Get<IHttpRequestBodyDetectionFeature>() is not { CanHaveBody: true })
		{
			await next(context);
			return;
		}
		var most = context.Features.Get<IHttpMaxRequestBodySizeFeature>()?.MaxRequestBodySize ?? SizeLimit.Usually;
		using var over = new CancellationTokenSource(patience + TimeSpan.FromSeconds(Math.Min(context.Request.ContentLength ?? most, most) / SlowestInSecond));
		await using var hangingUp = over.Token.Register(context.Abort);
		await next(context);
	});

	/// <summary>For a route that takes something to keep from many. Only a few are taken at once from each.</summary>
	public static RouteHandlerBuilder TakesUploads(this RouteHandlerBuilder route, long most) => route.RequireRateLimiting(Uploads).WithMetadata(new SizeLimit(most));

	/// <summary>For a route that invites somebody.</summary>
	public static RouteHandlerBuilder Invites(this RouteHandlerBuilder route) => route.RequireRateLimiting(Invitations);

	private static RateLimitPartition<string> PerMinute(string who, int most) =>
		RateLimitPartition.GetFixedWindowLimiter(who, _ => new FixedWindowRateLimiterOptions { PermitLimit = most, Window = TimeSpan.FromMinutes(1) });
}
