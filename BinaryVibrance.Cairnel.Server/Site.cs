using BinaryVibrance.Cairnel.Server.Logs;
using BinaryVibrance.Cairnel.Server.Pieces;
using System.Text.Json.Serialization.Metadata;
using BinaryVibrance.Cairnel.Server.Bugs;
using BinaryVibrance.Cairnel.Server.Games;
using BinaryVibrance.Cairnel.Server.Groups;
using BinaryVibrance.Cairnel.Server.Keys;
using BinaryVibrance.Cairnel.Server.Openers;
using BinaryVibrance.Cairnel.Server.Page;
using BinaryVibrance.Cairnel.Server.People;
using BinaryVibrance.Cairnel.Server.Pictures;
using BinaryVibrance.Cairnel.Server.Plans;
using BinaryVibrance.Cairnel.Server.Questions;
using BinaryVibrance.Cairnel.Server.Sessions;
using BinaryVibrance.Cairnel.Server.Settled;
using BinaryVibrance.Cairnel.Server.Talks;
using BinaryVibrance.Cairnel.Server.Versions;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>
/// The whole server. It is open to the world, so nothing is taken, listed or read without a key. The owner's is in its data
/// folder, as <c>owner-key</c>, and makes all the others.
/// </summary>
public static class Site
{
	/// <param name="data">The folder that everything is kept in.</param>
	/// <param name="url">Where it listens.</param>
	/// <param name="patience">How long anything that is sent may take, on top of what it needs on a slow line.</param>
	public static WebApplication Make(string data, string url, TimeSpan? patience = null)
	{
		Directory.CreateDirectory(data);
		var people = new PeopleStore(Path.Combine(data, "people.json"));
		var settings = GitHubSettings.In(Path.Combine(data, "github.json"));
		var gitHub = new GitHub(settings);

		var builder = WebApplication.CreateSlimBuilder();
		builder.WebHost.UseUrls(url);
		builder.WebHost.ConfigureKestrel(static kestrel => (kestrel.AddServerHeader, kestrel.Limits.MaxRequestBodySize) = (false, SizeLimit.Usually));
		builder.Logging.SetMinimumLevel(LogLevel.Warning);
		builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Error);
		builder.Services.ConfigureHttpJsonOptions(static json =>
		{
			FormatJson.Set(json.SerializerOptions);
			json.SerializerOptions.TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { SeenTalk.AddTo } };
		});
		builder.Services.AddSingleton(people);
		// Made here, so that it is disposed with the server
		builder.Services.AddSingleton(_ => gitHub);
		builder.Services.AddLimits();
		builder.Services.AddGamesInBrowsers();
		builder.Services.AddSmallAnswers();
		builder.Services.AddSignIn(data, people, gitHub, settings);

		var app = builder.Build();
		app.UseSafeAnswers();
		app.UseResponseCompression();
		app.UseCors();
		app.UseDoor(OwnerKey.In(Path.Combine(data, "owner-key")), people, new GameShelf(Path.Combine(data, "games"), people, app.Logger, app.Lifetime.ApplicationStopping));
		app.UsePatience(patience ?? Limits.Patience);

		app.MapPage();
		app.MapGet("/status", static () => Results.Text("ok")).Needs(May.Nothing);
		app.MapSignIn(settings);
		app.MapPeople();
		app.MapGames();
		var game = app.MapGroup("/games/{game}");
		game.MapKeys();
		game.MapCrew();
		game.MapVersions();
		game.MapSessions();
		game.MapBugs();
		game.MapGroups();
		game.MapQuestions();
		game.MapSettled();
		game.MapPlans();
		game.MapPictures();
		game.MapPieces();
		game.MapLog();
		game.MapOpeners();
		return app;
	}
}
