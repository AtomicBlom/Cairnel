using BinaryVibrance.Cairnel.Server;

// Listens where ASPNETCORE_URLS says, and keeps everything in the folder that CAIRNEL_DATA says
var data = Environment.GetEnvironmentVariable("CAIRNEL_DATA") ?? Path.Combine(AppContext.BaseDirectory, "data");
var url = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5080";
await Site.Make(data, url).RunAsync();
