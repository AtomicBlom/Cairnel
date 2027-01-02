using System.Security.Claims;
using BinaryVibrance.Cairnel.Server.Keys;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.DataProtection;

namespace BinaryVibrance.Cairnel.Server.People;

/// <summary>
/// How somebody comes in without a key: GitHub says who they are, and from then on a cookie does. Everything that GitHub is asked for
/// is who they are, and nothing that it gives is kept but that.
/// </summary>
internal static class SignIn
{
	private const string Cookie = "cookie";
	private const string AtGitHub = "github";
	private const string Invitation = "invitation";
	private static readonly TimeSpan StaysIn = TimeSpan.FromDays(30);

	/// <param name="settings">What the server is to GitHub, or null if nobody can sign in there.</param>
	public static void AddSignIn(this IServiceCollection services, string data, PeopleStore people, GitHub gitHub, GitHubSettings? settings)
	{
		// What cookies are signed with is kept, or everybody would be signed out each time that the server starts
		services.AddDataProtection().SetApplicationName("cairnel").PersistKeysToFileSystem(Private(Path.Combine(data, "sign-in-keys")));
		var ways = services.AddAuthentication(Cookie).AddCookie(Cookie, cookie =>
		{
			// A browser takes a name that begins like this only from this very server, and only over HTTPS
			cookie.Cookie.Name = "__Host-cairnel";
			cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
			cookie.Cookie.SameSite = SameSiteMode.Lax;
			cookie.ExpireTimeSpan = StaysIn;
			cookie.Events.OnValidatePrincipal = context =>
			{
				if (Among(people, context.Principal) is null)
					context.RejectPrincipal();
				return Task.CompletedTask;
			};
		});
		if (settings is null)
			return;
		ways.AddOAuth(AtGitHub, oauth =>
		{
			(oauth.ClientId, oauth.ClientSecret) = (settings.Id, settings.Secret);
			oauth.AuthorizationEndpoint = $"{settings.Site}/login/oauth/authorize";
			oauth.TokenEndpoint = $"{settings.Site}/login/oauth/access_token";
			oauth.CallbackPath = "/sign-in/back";
			oauth.UsePkce = true;
			// As with the other, so that no neighbour of this server can set it, and have somebody signed in as somebody else
			(oauth.CorrelationCookie.Name, oauth.CorrelationCookie.Path) = ("__Host-cairnel-", "/");
			oauth.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
			oauth.CorrelationCookie.SameSite = SameSiteMode.Lax;
			oauth.Events = new OAuthEvents
			{
				OnCreatingTicket = async context =>
				{
					var account = await gitHub.WhoGave(context.AccessToken!, context.HttpContext.RequestAborted) ?? throw new InvalidDataException("GitHub let somebody in who is no person.");
					if (people.Welcome(account) is { } person)
						context.Identity!.AddClaims([new Claim(ClaimTypes.NameIdentifier, $"{person.Id}"), new Claim(Invitation, $"{person.Invitation}")]);
				},
				OnTicketReceived = context =>
				{
					if (Among(people, context.Principal) is null)
					{
						context.HandleResponse();
						context.Response.Redirect("/?uninvited");
					}
					return Task.CompletedTask;
				},
				OnRemoteFailure = static context =>
				{
					context.HandleResponse();
					context.Response.Redirect("/?failed");
					return Task.CompletedTask;
				},
			};
		});
	}

	public static void MapSignIn(this WebApplication app, GitHubSettings? settings)
	{
		app.MapGet("/sign-in", () => settings is null ? Results.Redirect("/") : Results.Challenge(new AuthenticationProperties { RedirectUri = "/", IsPersistent = true }, [AtGitHub])).Needs(May.Nothing);
		app.MapPost("/sign-out", static async (HttpContext context) =>
		{
			await context.SignOutAsync(Cookie);
			return Results.NoContent();
		}).Needs(May.Enter);
		app.MapGet("/me", (Visitor visitor) => Results.Json(new { CanSignIn = settings is not null, visitor.Person?.Name, IsOwner = visitor.Person?.IsOwner is true, AddsGames = visitor.May.HasFlag(May.Add), Version = visitor.IsStranger && visitor.Person is null ? null : Release.Now })).Needs(May.Nothing);
	}

	/// <summary>Who is calling, if they have signed in.</summary>
	public static async Task<Person?> WhoIs(HttpContext context, PeopleStore people)
	{
		// The cookie goes along with whatever any page has a browser ask for, so a change has to come from a page of this server
		var isOnlyLooking = HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method);
		if (!isOnlyLooking && context.Request.Headers["Sec-Fetch-Site"] != "same-origin")
			return null;
		return await context.AuthenticateAsync(Cookie) is { Succeeded: true, Principal: var principal } ? Among(people, principal) : null;
	}

	/// <summary>Who somebody is of those who are invited now, or null if that is none of them.</summary>
	private static Person? Among(PeopleStore people, ClaimsPrincipal? principal) =>
		long.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && people.Find(id) is { } person && principal.FindFirstValue(Invitation) == $"{person.Invitation}" ? person : null;

	// Nobody else on the computer has any business in there
	private static DirectoryInfo Private(string path) =>
		OperatingSystem.IsWindows() ? Directory.CreateDirectory(path) : Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
}
