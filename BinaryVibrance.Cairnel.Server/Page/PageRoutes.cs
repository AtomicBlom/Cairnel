using BinaryVibrance.Cairnel.Server.Keys;

namespace BinaryVibrance.Cairnel.Server.Page;

/// <summary>The page itself, which anybody can have. What is in it, it asks the server for, as whoever is looking at it.</summary>
internal static class PageRoutes
{
	// It runs nothing and asks for nothing but what is here, whatever a player has written
	private const string Policy = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

	public static void MapPage(this WebApplication app)
	{
		Show("/", "index.html", "text/html; charset=utf-8");
		Show("/page.css", "page.css", "text/css; charset=utf-8");
		Show("/page.js", "page.js", "text/javascript; charset=utf-8");

		void Show(string path, string file, string type)
		{
			var contents = Read(file);
			app.MapGet(path, (HttpContext context) =>
			{
				context.Response.Headers.ContentSecurityPolicy = Policy;
				return Results.Bytes(contents, type);
			}).Needs(May.Nothing);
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
