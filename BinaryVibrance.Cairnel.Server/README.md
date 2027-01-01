# BinaryVibrance.Cairnel.Server

The [Cairnel](https://github.com/AtomicBlom/Cairnel) server, for the tests of a game to run in their own process, so that what
the game sends is tried against the real one.

```csharp
using BinaryVibrance.Cairnel.Server;

var site = Site.Make(folder, "http://127.0.0.1:0");
await site.StartAsync();
var address = new Uri(site.Urls.Single());
```

The owner's key is in `owner-key` in that folder. [The HTTP interface](https://github.com/AtomicBlom/Cairnel/blob/main/docs/interface.md)
says how to register a game with it and make the other keys.

To install a server, see [the guide](https://github.com/AtomicBlom/Cairnel/blob/main/docs/installing.md) instead.
