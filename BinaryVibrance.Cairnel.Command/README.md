# BinaryVibrance.Cairnel.Command

The command `cairnel`, for whoever works on a game that has a [Cairnel](https://github.com/AtomicBlom/Cairnel) server, and for the
programs that help them. It asks what there is to settle, suggests how, says what was decided before and why, and keeps a copy of
that in the game's own repository. It also sorts bug reports, puts them in groups, and hands those out to whoever fixes them.

[The plugin for Claude Code](https://github.com/AtomicBlom/Cairnel/tree/main/plugin) has skills that go by it.

```sh
dotnet tool install BinaryVibrance.Cairnel.Command --create-manifest-if-needed
dotnet cairnel help
```

Checked in like that, everybody who has the game gets the same version with `dotnet tool restore`.

## What it needs

**In the game's repository, `cairnel.json`** says which game it is. Nothing in it is a secret:

```json
{ "game": "snail-post", "copy": "docs/settled" }
```

**On each computer, `work-server.txt`** has the server's address on its first line, and on its second a key that
whoever runs the game made for this computer, under *People and keys*. *Sorting and fixing* is enough for all of it. Give each
computer a key of its own, and never a trusted one: that one decides. It goes in a folder for the game:

| | |
|---|---|
| Windows | `%LOCALAPPDATA%\BinaryVibrance\Cairnel\snail-post` |
| Linux | `~/.local/share/BinaryVibrance/Cairnel/snail-post` |

The page offers the key as that file when it is made, with the address in it, so it only has to be put there.

To have it somewhere else, name a file below the home folder in `cairnel.json`, as `"key"`.

## Settling something

```sh
cairnel decided heron pond                       # what was settled about it before, and what was dropped
cairnel ask "Does the heron come back?" known.md --tags "the heron, endings" --reports 1001 --quote "1001: is it gone for good"
cairnel page the-heron heron.md                  # what is so now, in a file to be changed
cairnel suggest 1009 "It comes back in the spring" why.md heron.md --or "It never comes back" --or "Ask me in the spring"
cairnel next                                     # wait until somebody has said something, or settled it
cairnel heard 1009 3                             # once something has come of that, and you had read three messages
```

**A suggestion is the change itself.** Write in the file what the page would say if it were so, and not that something is different.
Whoever runs the game sees what goes and what comes. A yes changes the page, and keeps why, what was overturned, and their words.

**Another way can be one that only needs a yes as well**, if it has files of its own behind it: `--or "It never comes back" why-not.md
never.md`. Without any it goes back to whoever asked.

**Nobody can say yes with this command.** That takes whoever runs the game, on the page or with a key that they keep to themselves.

## Planning something big

What is too much for one yes is a plan, whose parts are agreed one by one:

```sh
cairnel plan the-flood "The flood" what-for.md   # begin it, and say in a few lines what it is for
cairnel part the-flood/the-heron "Where the heron goes"          # a part that is still to be written
cairnel part the-flood/the-dam "The dam" dam.md why.md           # have somebody say yes to one
cairnel plan the-flood                           # all that was agreed, and how far each part is
cairnel page the-flood/the-dam dam.md --suggested                # what is being suggested, to make it better
```

- **A part says how to tell that it is right**, below a heading with those words, as whoever builds it may know nothing else.
- **A yes to a part can change what is settled too**: put the pages behind it, as `suggest` takes them.
- **A better one takes the place of what is being asked.** Whatever you don't give again stays as it was there, such as those pages and the other ways.
- **A plan stays on the server.** `copy` leaves it out. What should last goes in a page of what is settled.
- Once a part is in the game, say so with `built`, as for anything else that was decided.

`![The dam](dam.png)` in a file shows the picture that is beside it, or in a folder there. It is sent along, in everything that is Markdown. Nothing else on the computer can be
shown like that, as a text may quote what a stranger wrote.

## Sorting and fixing

Whoever sorts puts reports that one person would fix in one go in a group, and says what is wrong. Whoever fixes takes one, on any computer, and
nobody else gets the same:

```sh
cairnel next                                     # wait until something has to be sorted, answered or checked, and show that
cairnel reports pipe                             # has somebody reported it before?
cairnel report 1001 --into captures              # all of it, with its pictures
cairnel suggest 1001 "It hangs from the wall" why.md --asks "How does the pipe stay up?" --quote "it just floats"
cairnel group pipes 1001 1004                    # begin a group, or add to it
cairnel group pipes pipes.md                     # have it in a file, to write in what is wrong and how to check it
cairnel ready pipes pipes.md                     # it can be fixed

cairnel take                                     # wait for a group, and begin on it (--no-wait for only what is there)
cairnel mended 1001 "It goes down to the ground now." captures/after.png
cairnel fixed pipes HEAD                         # it can be checked
cairnel done pipes                               # it was, so its reports are closed. `back` sends it back
```

- **Each thing that a report leaves open is a suggestion of its own**, and is answered by itself. One that goes by a yes to another comes
  `--after 1`, and can't be answered before that.
- **What a player sent, or a program found, can't be in a group** before whoever runs the game has said that it is to be dealt with. `tried` and
  `suggest` get it that far.
- **A group can't be taken for five minutes** after `ready`, as what belongs with it often comes right after, unless that had `--now`. Nor while whoever
  runs the game has something to say about it, or while a report in it waits for a question.
- **Nothing is kept on the computer.** All of it is on the server, so a session can stop at any point and another goes on.

## The copy

`cairnel copy` writes a file for each page: what is so now, and below it every decision that led there, with what it took away and why.
Bring the pages along in the commit that makes them so in the game, and say so on the server:

```sh
cairnel copy the-heron
git commit -am "Have the heron come back in the spring (1010)"
cairnel built 1010 "$(git rev-parse --short HEAD)"
```

An old version of the game then has what was settled at the time. `cairnel copy --check` fails if the copy isn't what the server says.
