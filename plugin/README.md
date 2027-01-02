# Cairnel for Claude Code

A plugin that has Claude Code sort the bug reports of a game that has a [Cairnel](https://github.com/AtomicBlom/Cairnel) server, fix them,
plan what is big, and talk over what there is to settle. It is skills and nothing else: all that they do goes through [the command
`cairnel`](../BinaryVibrance.Cairnel.Command), with a key that can suggest and never decide.

| | |
|---|---|
| `/cairnel:setup` | Has a project work with its server: the command, `cairnel.json`, the key, and what is special about the project |
| `/cairnel:sort` | Watches what comes in, tries it, puts it in groups, asks what has to be settled, and checks what was fixed |
| `/cairnel:fix` | Takes a group that came from reports or from a plan, builds it, and shows what is different. Several can, on several computers |
| `/cairnel:discuss` | Talks one question through at a time, and writes down what was decided and why |
| `/cairnel:plan` | Plans what is too big to settle at once, and has each part agreed by itself |
| `/cairnel:report` | Lodges what came up while a session was at something else |

Claude uses them by itself when they fit, so nobody has to type those.

## Having it

The plugin is in this repository and in no directory of plugins, so Claude Code has to be told once where it is. In a project:

```
/plugin install cairnel --marketplace AtomicBlom/Cairnel
```

Then say `/cairnel:setup`. It can check into the project that it uses the plugin. Everybody else who works on it then only installs it.

It has no version of its own, so each change to it here is a new one. Claude Code doesn't look for those by itself unless you say so: `claude
plugin update cairnel@cairnel` gets the newest.

It needs 0.10.0 of the command and of the server. `dotnet cairnel help` has `cairnel news` if it is new enough.

**Update the server, and the command follows.** From 0.11.0 on it says when the server is newer, and Claude then [brings it up to date](updating.md) in the project,
commits that, and tells you.

## What a project adds

The skills know Cairnel and nothing about your game. They look for three files in the project, in `docs/cairnel/`, and go by those before anything
else: `sorting.md`, `fixing.md` and `deciding.md`, which planning goes by as well. Each can be missing. `/cairnel:setup` finds out what belongs in them and writes them with you.

## Trying a change to it

```sh
claude plugin validate plugin
claude --plugin-dir ./plugin
```

The second has it for one session, as it is in your checkout.
