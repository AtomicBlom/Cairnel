using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Sessions;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>
/// The whole server. It is open to the world, so nothing is taken, listed or read without a key. The owner's is in its data
/// folder, as <c>owner-key</c>, and makes all the others.
/// </summary>
public static class Site
{
	public static WebApplication Make(string data, string url)
	{
		Directory.CreateDirectory(data);

		var builder = WebApplication.CreateSlimBuilder();
		builder.WebHost.UseUrls(url);
		builder.WebHost.ConfigureKestrel(static kestrel => (kestrel.AddServerHeader, kestrel.Limits.MaxRequestBodySize) = (false, SizeLimit.Usually));
		builder.Logging.SetMinimumLevel(LogLevel.Warning);
		builder.Services.ConfigureHttpJsonOptions(static json => FormatJson.Set(json.SerializerOptions));
		builder.Services.AddLimits();
		builder.Services.AddGamesInBrowsers();

		var app = builder.Build();
		app.UseSafeAnswers();
		app.UseCors();
		app.UseDoor(OwnerKey.In(Path.Combine(data, "owner-key")), new GameShelf(Path.Combine(data, "games"), app.Lifetime.ApplicationStopping));

		app.MapGet("/status", static () => Results.Text("ok")).Needs(May.Nothing);
		app.MapGames();
		var game = app.MapGroup("/games/{game}");
		game.MapKeys();
		game.MapVersions();
		game.MapSessions();
		game.MapBugs();
		game.MapGroups();
		return app;
	}
}
