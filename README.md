# Cairnel

A small server of your own for the games that you make. Games send it bug reports, and how they are played if the player
agrees to that. You ask it where players die, what nobody ever finds, and whether the last change helped.

It is one program with a folder to keep things in: no database, and nobody else's service but GitHub, for signing in. It
runs on anything that runs .NET or containers, and a Raspberry Pi is enough.

**A version says what exists. A player's game only says what happened in it.** You upload each version of a game with its
map, everything there is to find in it, and the events that it records. Each game defines its own. A player's game can
never send a map or a new kind of event, and what it says that doesn't fit its version is set aside, where you can see it.

## What there is so far

- **Games,** each with its own limits, its own data, and keys that do only what you say
- **Versions,** with their maps, things, events and traits, checked when you upload them
- **Sessions:** how a game was played, with recordings such as replays beside them
- **Bug reports,** with files such as a picture, and a live feed of new ones. Each says whether it is yours or a stranger's word
- **An inbox** of what waits for you: programs that sort bug reports ask what each leaves open, and suggest an answer. You accept that,
  pick another, write over it or talk it over. What they find by themselves waits there as well. A link can open what is suggested in a program of your own
- **Groups** of bug reports, each with a page, notes and a thread of its own, for several people or programs that share the work of
  fixing them
- **Questions** that have to be settled, each with what is suggested. A yes changes what is settled by itself
- **What is settled,** a page for each thing, that is always up to date. Press any sentence to see who decided it, why, and what was
  overturned for it. [A command](BinaryVibrance.Cairnel.Command) keeps a copy of it in the game's own repository
- **Plans** for what is too big to be settled at once. You agree each part by itself, and see which are left to write, to agree and to build
- **A log** of who builds what, on which computer, and what waits for what. Each computer gets only what it can do, no two change the same file, and what one has to tell
  the others is read before anybody is done. While you play, you can have only fixes be given out
- **People** who sign in with GitHub, by invitation only, and who look at a game, sort its bug reports or run it. Friends can
  have games of their own on your server
- **Packages** for .NET games and for their deploys, and [a plain HTTP interface](docs/interface.md) for everything else
- **A plugin for Claude Code**, which sorts bug reports, fixes them and talks over what there is to settle. See [what it does](plugin)
- **A page** that shows it on the game's own map: where players have been, what nobody finds, whatever else the version asks, the way
  that each session went, and every bug report with its picture

## Trying it

With the [.NET 11 SDK](https://dotnet.microsoft.com/download):

```sh
git clone https://github.com/AtomicBlom/Cairnel
cd Cairnel
dotnet run --project BinaryVibrance.Cairnel.Server
```

It listens on `http://localhost:5080`. The first time, it makes the owner's key, which registers games and makes all of the
other keys. It is in `owner-key`, in the folder that `CAIRNEL_DATA` says, or in `data` beside the program.

To keep it running somewhere, see [installing it](docs/installing.md).

## Documentation

| | |
|---|---|
| [Installing it](docs/installing.md) | Running it for real: a container, a web server in front of it, and keys |
| [The packages](docs/packages.md) | What a game and its deploy use, and how to get them |
| [What a version and a session hold](docs/format.md) | The files that you upload, and the lines that a game sends |
| [The plugin for Claude Code](plugin) | Having sessions sort, fix and settle things |
| [Reports](docs/reports.md) | What a version can ask of what was played |
| [The HTTP interface](docs/interface.md) | Everything that can be asked of it, and the key that it takes |
| [An example](docs/example) | A made-up game about a snail that carries letters |

## Building and testing

```sh
dotnet build BinaryVibrance.Cairnel.slnx
dotnet run --project BinaryVibrance.Cairnel.Tests
node --test "BinaryVibrance.Cairnel.Tests/Page/*.test.mjs"
```

MIT licensed: see [LICENSE](LICENSE).
