using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>How much may be asked of the server, by strangers above all.</summary>
internal static class Limits
{
	private const string Uploads = "uploads";
	private const string Invitations = "invitations";
	private const int MostUploadsAtOnce = 4;
	private const int MostInvitationsInHour = 30;
	private const int MostInMinute = 60;
	private const int MostWorkInMinute = 3000;

	public static void AddLimits(this IServiceCollection services) => services.AddRateLimiter(static limits =>
	{
		limits.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
		// A wrong key counts against whoever tries it, so that it can't be guessed at. The one in the game is no secret
		limits.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(static context => Visitor.Of(context) is var visitor && (visitor.May & ~May.Send) != 0
			? PerMinute(visitor.Name, MostWorkInMinute)
			: PerMinute(Callers.AddressOf(context), MostInMinute));
		limits.AddConcurrencyLimiter(Uploads, static uploads => uploads.PermitLimit = MostUploadsAtOnce);
		// GitHub is asked for each, and it only answers a server so often
		limits.AddPolicy(Invitations, static context => RateLimitPartition.GetFixedWindowLimiter(Visitor.Of(context).Name, static _ => new FixedWindowRateLimiterOptions { PermitLimit = MostInvitationsInHour, Window = TimeSpan.FromHours(1) }));
	});

	/// <summary>For a route that takes something big. Only a few are taken at once.</summary>
	public static RouteHandlerBuilder TakesUploads(this RouteHandlerBuilder route, long most) => route.RequireRateLimiting(Uploads).WithMetadata(new SizeLimit(most));

	/// <summary>For a route that invites somebody.</summary>
	public static RouteHandlerBuilder Invites(this RouteHandlerBuilder route) => route.RequireRateLimiting(Invitations);

	private static RateLimitPartition<string> PerMinute(string who, int most) =>
		RateLimitPartition.GetFixedWindowLimiter(who, _ => new FixedWindowRateLimiterOptions { PermitLimit = most, Window = TimeSpan.FromMinutes(1) });
}
