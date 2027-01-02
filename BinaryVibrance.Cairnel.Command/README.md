# BinaryVibrance.Cairnel.Command

The command `cairnel`, for whoever works on a game that has a [Cairnel](https://github.com/AtomicBlom/Cairnel) server, and for the
programs that help them. It asks what there is to settle, suggests how, says what was decided before and why, and keeps a copy of
that in the game's own repository. It also sorts bug reports, puts them and what was planned in groups, and hands those out to whoever
fixes and builds, on any computer.

[The plugin for Claude Code](https://github.com/AtomicBlom/Cairnel/tree/main/plugin) has skills that go by it.

```sh
dotnet tool install BinaryVibrance.Cairnel.Command --create-manifest-if-needed
dotnet cairnel help
```

Checked in like that, everybody who has the game gets the same version with `dotnet tool restore`.

**Bring the server up to date before the command.** One that is newer than its server stops before it changes anything, and says how to go back to the one
that goes with it. An older one goes on, and says that there is a newer one. See [what a version promises](https://github.com/AtomicBlom/Cairnel/blob/main/docs/packages.md#what-a-version-promises).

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

## Building together

A group can build parts of plans as well, and say what it waits for. Nobody has to hand out the work by hand, or write lists for each computer:

```sh
cairnel group dam-art the-flood/the-dam --needs blender --alone heron.blend
cairnel group dam-room the-flood/the-dam 1004 --after dam-art
cairnel groups                                   # how far each is, and what it waits for

cairnel has blender                              # once on each computer: what it has that not every one does
cairnel take                                     # the next that this computer can do, with what the plan says of it
cairnel mended the-flood/the-dam "It breaks at night." captures/dam.png
cairnel tell dam-room "The dam is 40 wide"       # whoever builds that has to read it before they are done
cairnel news                                     # what has come since that you have to know
cairnel free dam-art heron.blend                 # others can change that now, and you go on
cairnel log                                      # what happened last
```

- **Each of `--after`, `--needs` and `--alone` says all of it**, and `nothing` has there be none any more. The first takes groups, which have to be in the game, and questions, which have to be settled.
- **Nobody gets what goes against something else**: two that change the same file are built one after the other. What would have two wait for each other for ever can't be written.
- **Everybody is told by the name of the folder that they build in**, and on which computer that is. So take a group, tell others and ask for news in the same folder.
- **`tell --everybody`** is for everybody who builds something at that moment, and `--for-now` for everybody until `over` takes it back.
- **Nothing can be called `fixed` while there is something that you haven't read.** That is also so if a part was changed since you began, or something was sent back that yours comes after.
- **`ask … --after dam-room`** is for what somebody has to see or try first. They are asked once that is in the game.

## The copy

`cairnel copy` writes a file for each page: what is so now, and below it every decision that led there, with what it took away and why.
Bring the pages along in the commit that makes them so in the game, and say so on the server:

```sh
cairnel copy the-heron
git commit -am "Have the heron come back in the spring (1010)"
cairnel built 1010 "$(git rev-parse --short HEAD)"
```

An old version of the game then has what was settled at the time. `cairnel copy --check` fails if the copy isn't what the server says.
