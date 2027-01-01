# BinaryVibrance.Cairnel.Tools

Describes a version of a game and uploads it to a [Cairnel](https://github.com/AtomicBlom/Cairnel) server, for a deploy to do
before the version goes out.

```csharp
using BinaryVibrance.Cairnel.Format;
using BinaryVibrance.Cairnel.Format.Fields;
using BinaryVibrance.Cairnel.Tools;

var checkout = new Checkout(".");
var version = new VersionDraft(checkout.VersionName)
{
	Commit = checkout.Commit,
	Things = [new Thing("foe", "heron", "The Heron", "pond", 9, 2), new Thing("letter", "for-the-toad", "A letter for the toad", "wall", 12, 3)],
	Maps = [new DraftMap("garden", "The Garden", [new Piece("wall", 0, 0, 30, 8, "The Warm Wall"), new Piece("pond", 30, 0, 20, 8, "The Pond")])],
	Events = new Dictionary<string, EventKind>
	{
		["fight"] = new(new Dictionary<string, Field> { ["foe"] = Field.Thing("foe"), ["outcome"] = Field.OneOf("won", "lost"), ["seconds"] = Field.Time }),
	},
	Traits = new Dictionary<string, Field> { ["slowly"] = Field.Yes },
}.Build();

using var uploader = new VersionUploader(new Uri("https://cairnel.example.com"), "snail-post", versionKey);
await uploader.Upload(version);
```

- **Only what the server hasn't got is sent,** and uploading the same version again does no harm.
- **Whatever is wrong** is in `version.Problems`, before anything is sent.
- **`uploader.Before(checkout)`** finds the version that came before, and `checkout.ChangesSince(commit)` what has changed since.
  They are for `Previous` and `Changes`. Ask `uploader.Has(name)` first, as a version that is there already stays as it is.
- **`checkout.VersionName`** is the commit. With changes that aren't committed it has a little more, which is different for each.
  The game has to give `CairnelClient` the same name.

## In a game's own tests

`version.Check(lines)` holds the lines of a session against the version, just as the server does, and says which don't fit and
why. So a test can play a little with a `MemoryStorage`, read what was recorded, and find a misspelt field before a player does.
