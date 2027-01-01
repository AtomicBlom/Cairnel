using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Page;

/// <summary>The page itself, which anybody can have. What is in it, it asks the server for, as whoever is looking at it.</summary>
internal static class PageRoutes
{
	// It runs nothing and asks for nothing but what is here, whatever a player has written
	private const string Policy = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; media-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

	public static void MapPage(this WebApplication app)
	{
		var files = typeof(PageRoutes).Assembly.GetManifestResourceNames().Where(static name => Path.GetExtension(name) is ".html" or ".css" or ".js").ToDictionary(static name => name, Read);
		app.MapGet("/", (HttpContext context) => Show(context, "index.html")).Needs(May.Nothing);
		app.MapGet("/page/{file}", (HttpContext context, string file) => Show(context, file)).Needs(May.Nothing);

		IResult Show(HttpContext context, string file)
		{
			if (!files.TryGetValue(file, out var contents))
				return Results.NotFound();
			context.Response.Headers.ContentSecurityPolicy = Policy;
			return Results.Bytes(contents, Path.GetExtension(file) switch { ".html" => "text/html; charset=utf-8", ".css" => "text/css; charset=utf-8", _ => "text/javascript; charset=utf-8" });
		}
	}

	private static byte[] Read(string file)
	{
		using var from = typeof(PageRoutes).Assembly.GetManifestResourceStream(file) ?? throw new FileNotFoundException("It was left out of the build.", file);
		using var to = new MemoryStream();
		from.CopyTo(to);
		return to.ToArray();
	}
}
