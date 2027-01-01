# BinaryVibrance.Cairnel.Client

Sends a game's bug reports to a [Cairnel](https://github.com/AtomicBlom/Cairnel) server, and how it is played if the player
agrees to that. It needs nothing but .NET, and works trimmed and with Native AOT.

```csharp
using BinaryVibrance.Cairnel.Client;
using BinaryVibrance.Cairnel.Client.Storage;

var server = new GameServer(new Uri("https://cairnel.example.com"), "snail-post", sendKey);
using var cairnel = new CairnelClient(server, new FolderStorage(folder), version: "0.2");
```

Have one for as long as the game is open. Nothing that you ask of it waits for the server or throws because of one. What
can't be sent stays in the folder, and goes the next time.

## Ask first

Nothing is recorded until the player has agreed. Ask in your own words, and say what you record.

```csharp
if (cairnel.Consent.IsGiven is null)
	cairnel.Consent.Answer(AskThePlayer());
```

`Consent.DeleteEverything()` has all that was sent be deleted on the server. It is a no as well.

## Record a session

```csharp
cairnel.Session.Begin(new Dictionary<string, FieldValue> { ["slowly"] = false });

var run = Id.New();
cairnel.Session.Add(GameEvent.Began(0, run, RunMap.Named("garden")));
cairnel.Session.Add(GameEvent.At(4.5, new Place("wall", 3.5, 1)));
cairnel.Session.Add(GameEvent.Reached(9.2, "letter", "for-the-toad"));
cairnel.Session.Add(new GameEvent("fight", 61.8) { Place = new Place("pond", 9, 2), ["foe"] = "heron", ["outcome"] = "won", ["seconds"] = 17.5 });
cairnel.Session.Add(GameEvent.Ended(90, run, "finished"));

cairnel.Session.End();
```

Without a yes none of that does anything, so the game needn't ask each time. The times are in seconds since the session began,
by whatever clock the game goes by. Which events there are, and their fields, is up to
[the version that you upload](https://github.com/AtomicBlom/Cairnel/blob/main/docs/format.md).

`Session.AddRecording(bytes)` sends a file beside the session, such as a replay. What it returns goes into a field of an event.

## Send a bug report

```csharp
var bug = cairnel.Bugs.Send("The heron is stuck", new Dictionary<string, string> { ["Where"] = "The Pond" }, files: new BugFile("screen.png", picture));
```

`place:` and `time:` say where it was and how far into the session, so that the page can show it on the map. `marks:` is what the player
drew over the picture, each with its shape, its place and what they wrote there. Leave the picture itself as it was, as the page draws them.

With a `trusted` key in place of the `send` key, the server takes what the game sends for your own. Use one in the builds on your own
computers, and **never in one that you give away**.

Look at `bug.State` and `bug.Number` whenever you like, to tell the player what became of it. Bug reports are sent whether or
not the player agreed to be recorded. If they didn't, nothing in one says whose it is.

`Bugs.Crashed(exception.ToString())` is for when the game is going down. It is in the folder by the time that it returns, and is
sent the next time.

`Bugs.SendEarlier(version, made, …)` is for reports that the game kept before it had a server to send them to.

## In a browser

There is no folder there, so give it an `IStorage` of your own that keeps things where the game keeps its saves. Without one,
`MemoryStorage` lasts for as long as the page is open.
