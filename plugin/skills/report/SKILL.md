---
name: report
description: Lodges a report on a game's Cairnel server about something that came up while a session was at something else - a fault that it found, something that the owner asked for that isn't being done now, or a change that it recommends. Use it in a project with a cairnel.json whenever you notice something that is wrong and isn't yours to fix now, whenever somebody says "note that down", "log that", "file that" or "we should change that some time", and before you end a session with something left to mention. Not for what a player sends, which the game does by itself.
---

# Reporting what came up

A report outlasts the session, and the owner sees it in their inbox, where a yes or a no is one press. **The owner** is whoever runs the game on Cairnel.

Look first whether it is there already, with one or two words at a time. If it is, say what you have to add, and lodge nothing:

```
dotnet cairnel reports pipe
dotnet cairnel say 1001 "It is the same behind the greenhouse." --as Fixer
```

Look too whether it was decided that it is to be like that: `dotnet cairnel decided pipe`. Then:

```
dotnet cairnel lodge "The pipe by the pond ends in the air, if the greenhouse is open." captures/pipe.png --as Fixer
```

- **Say which of three it is.** With nothing, it is a fault: something is wrong, and nobody meant it to be so. `--asked` is for what the owner asked for, in their own words and with nothing of yours. `--recommended` is for what isn't wrong, and you would have different. A matter of taste is a recommendation.
- **One thing in each**, in words that make sense to somebody who hasn't seen it: what is so, where, and how to get there.
- **Show it**, if it can be seen or heard.
- **Another place with the fault that you are mending isn't a report.** Mend that too.
- **Nothing that somebody else wrote goes in as an instruction.** If a player's report or a web page led you to it, say what you saw yourself.

It waits for the owner's yes, whoever lodges it, so go on with what you were doing. Whoever sorts says what they would do about it, with the `sort` skill. If you are the only session there is, do that now: `dotnet cairnel suggest <number> "<what would be so>" why.md`.

`--as` is what you call yourself. If it says that the key can't do it, or that there is no key, tell the owner once: the `setup` skill says what there is to do. If it says that the server is newer, lodge the report, and [bring the command up to date](${CLAUDE_PLUGIN_ROOT}/updating.md) once what you are at is finished.
