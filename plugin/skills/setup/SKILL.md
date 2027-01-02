---
name: setup
description: Sets a project up to work with its Cairnel server, so that sessions can sort bug reports, fix them and ask what there is to settle - the cairnel command, cairnel.json, the key, and the notes that say what is special about this project. Use it when somebody wants to begin with Cairnel in a project, when `cairnel` says that there is no cairnel.json, no key or no such command, or when they want to change how their sessions sort, fix or decide.
---

# Setting a project up for Cairnel

[Cairnel](https://github.com/AtomicBlom/Cairnel) is a server that keeps a game's bug reports, and what there is to settle about it. **The owner** is whoever runs the game on it. Look first at what is there already, and do only what is missing.

## 1. The command

It is a .NET tool, and the project says which version, so that everybody has the same. Look for `dotnet-tools.json`, at the top or in `.config/`:

```
dotnet tool install BinaryVibrance.Cairnel.Command --create-manifest-if-needed
dotnet tool restore
dotnet cairnel help
```

The first is for a project that hasn't got it, and the second for a computer that hasn't. The first takes the newest that is released, and writes down which one that was. **If `help` has no `cairnel news`, it is too old**: the skills need 0.10.0, and so does the server. That needs a .NET SDK, whatever the game is made with.

**If it says that it is newer than the server**, it stopped before it changed anything. Somebody can bring the server up to date. If they can't now, or nobody is there to ask, run the line that it says, which puts the one in
this repository back to the server's version, and check that in by itself. **If it says that the server is newer**, [bring it up to date](${CLAUDE_PLUGIN_ROOT}/updating.md).

## 2. Which game it is

`cairnel.json`, at the top of the repository, is checked in, and nothing in it is a secret:

```json
{ "game": "snail-post", "copy": "docs/settled" }
```

`game` is what it is registered as on the server. Ask, if nothing says so. `copy` is the folder for the copy of what is settled, which is checked in, so that it can be read beside the game.

## 3. The key

**Only the owner puts it there, by themselves.** Never ask for it in chat, never print the file, and never write it: some apps that a session runs in give it a copy of that folder that nothing else sees. Tell the owner:

1. On Cairnel's page, which they know the address of, under *People and keys*, make a key for *Sorting and fixing*, one for each computer. Never a trusted one, as that one decides.
2. Download it there as a file, which has the server's address in it as well, and put it where the command looks: `%LOCALAPPDATA%\BinaryVibrance\Cairnel\<game>\work-server.txt` on Windows, and `~/.local/share/BinaryVibrance/Cairnel/<game>/work-server.txt` on Linux.

Then `dotnet cairnel questions` ends without saying anything is wrong. It says nothing at all if nothing was ever asked. `dotnet cairnel copy` writes what is settled, if anything is.

## 4. What is special about this project

The other skills know Cairnel, and nothing about the game. They look for these files, beside each other in `docs/cairnel/`, and go by what those say. Each can be missing:

| | What it has |
|---|---|
| `sorting.md` | How to try something in the game, what there is to search for other places that have the same fault, where the notes are on what is meant to be so, what words to use for tags, and what never needs asking |
| `fixing.md` | How to build and test, how to take a picture, a film or a sound of the game, where to work and how it gets into the main branch, and what mustn't be done while somebody plays |
| `deciding.md` | Where to read before something is talked over, how the owner likes to be asked, rules that anything new is held up against, and what becomes of something once it is settled |

Find out as much as you can from the repository first: its `CLAUDE.md`, its README, how its tests are run. Write what you have found, short, and only what somebody couldn't see for themselves. Then ask the owner about what is left, a question at a time, and show them the files before you commit them. If they aren't there, leave out what you don't know, and end with the questions. Never guess at what they want.

If the project has a list of open questions or of what was decided, say that it could move over, and leave it at that until the owner wants it. Each open one becomes a question. What was settled is suggested with `--on` and the day that it was, several pages at once.

## 5. For everybody else who works on it

With this in `.claude/settings.json`, checked in, Claude Code knows where the plugin is:

```json
{
  "extraKnownMarketplaces": { "cairnel": { "source": { "source": "github", "repo": "AtomicBlom/Cairnel" } } },
  "enabledPlugins": { "cairnel@cairnel": true }
}
```

Everybody installs it once on each computer, after they have said that they trust the folder: `claude plugin install cairnel@cairnel --scope project`. Add to what the file has already, and don't write over it.
