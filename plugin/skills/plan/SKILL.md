---
name: plan
description: Plans something for a game that is too big to settle at once, such as a chapter of its story, a new place or a system with several pieces, and has whoever runs it agree each part by itself on its Cairnel server. Use it in a project with a cairnel.json whenever somebody wants to plan, design, lay out or think through something large before it is built, wants a plan changed or gone on with, or asks how far one is. One thing that a single yes settles is the discuss skill, and building what was agreed is the fix skill.
---

# Planning something big

**The owner** is whoever runs the game on Cairnel. A plan there has a few lines on what it is for, and parts that they say yes to one at a time, often on a phone. **This plans, and builds nothing.**

**Read `docs/cairnel/deciding.md` first**, if the project has one. It says where to read, and how the owner likes to be asked. What it says goes before what is here. If `dotnet cairnel` doesn't work, the `setup` skill says why. If it says that the server is newer, [bring it up to date](${CLAUDE_PLUGIN_ROOT}/updating.md) first.

## 1. What is there already

```
dotnet cairnel plans                  # each plan, and how far it is
dotnet cairnel plan the-flood         # all of one, with what was agreed about each part
dotnet cairnel decided flood pond     # what was settled about it before, and what was dropped
dotnet cairnel questions flood
```

Read what is settled about everything that it touches, and look at how the game is now. **If a question has to be answered before anything can be planned, that comes first**, with the `discuss` skill. A plan that guesses at it is written twice.

## 2. The plan, and its parts

```
dotnet cairnel plan the-flood "The flood" what-for.md --as Planner
dotnet cairnel part the-flood/the-dam "The dam" --as Planner
dotnet cairnel part the-flood/the-heron "Where the heron goes" --as Planner
```

- **The file says what it is for**, in a few lines: what the player gets from it, and what it leaves alone. What is to be agreed goes in a part, as nobody is asked about this.
- **A part is something that could get another answer than the others**, and that is read in a minute or two. What can't be understood without another part belongs in that one.
- **Name all that you know of at once**, so that the owner sees how big it is. Parts can be added, put in another order with `--parts the-dam,the-heron`, or left out until they have been agreed.
- Show the owner the list, and ask whether anything is missing, before you write out any part.

## 3. One part after another

Write first what the others depend on, and put it to the owner as soon as it is done. Two or three at a time are enough, as what they say to one often changes the next.

```
dotnet cairnel part the-flood/the-dam "The dam" dam.md why.md --title "The dam breaks at night, while everybody sleeps" --as Planner
```

**The first file is what the part says**, as it would be in the game, and as if it were so:

- What happens, or how it works, in short sentences. Each is kept by itself, with who agreed to it, so one sentence says one thing.
- **`## How to tell that it is right`** is required. It says what somebody looks at, tries or listens to once it is built, so that whoever builds it knows when they are done, and whoever checks it doesn't have to ask.
- **`## Left open`** is for what whoever builds it may choose. Anything else that is open is asked, and not hidden in the text.
- A picture, a map or a sketch where words don't do: `![The dam from the village](dam.png)`.

**The second file is why**, and what else was thought of. [Asking in a way that a yes answers](${CLAUDE_PLUGIN_ROOT}/asking.md) goes for it all, so `--title` is what a yes comes to. `--goes-by the-pond,the-flood/the-dam` names what it rests on, and `--or` another way to go about it.

- **What should be known for good belongs in what is settled**, and not in the plan, which is done with one day: who somebody is, or how something works everywhere. Put that page behind the two files, and the same yes changes it too.
- **Don't ask about a part again in chat.** Only a yes on Cairnel's page agrees to it, and no session can give it.

## 4. What the owner says

`dotnet cairnel next questions` waits until they have said something, and shows it. Run it in the background.

- **They said something about a part, or asked for something else**: get what you suggested with `dotnet cairnel page the-flood/the-dam dam.md --suggested`, change only that, and run `part` again. It takes the place of what was there, and they are shown what is new. Pages and other ways that you don't give again stay as they were.
- **They asked a question of their own about a part that is agreed**: run `part` with what it would say by that, and it answers theirs.
- **They only want to know something**: answer with `dotnet cairnel say <number> "<words>"`.
- **It turns something over that was agreed**: begin with `dotnet cairnel page the-flood/the-dam dam.md`, which has that, and suggest it again. What rests on it says `DOES IT STILL HOLD` afterwards. Look at each, and say `dotnet cairnel holds the-flood/the-heron` if it does.

## 5. Once it is agreed

**What is agreed becomes pieces of work**, which whoever builds takes one at a time with the `fix` skill, on any computer. They are groups, as for bug reports, and can have some of those in them too:

```
dotnet cairnel group dam-art the-flood/the-dam --needs blender --alone heron.blend
dotnet cairnel group dam-room the-flood/the-dam 1004 --after dam-art
dotnet cairnel group dam-art dam-art.md
dotnet cairnel ready dam-art dam-art.md
```

- **A piece is as much as one session gets into the game in one go.** It can take from several parts, and a part can go into several. Then write in each what of it is to be done there. If somebody would wait for half of a piece, it is two.
- **Pictures and code are two pieces** if they need something different, and the second comes `--after` the first. So is whatever several others wait for.
- **`--needs`** is for what not every computer has, in the words that `dotnet cairnel has` shows. It says at once if none has it.
- **`--alone`** is for a file that git can't merge, or that everybody would change.
- **What the owner has to see or try first is a question that comes after a piece**: `dotnet cairnel ask "Is the flood too fast?" known.md --after dam-room --pages the-flood/the-dam`. It is in their inbox once that is in the game.
- Say what there is as soon as it is agreed. `dotnet cairnel groups` shows who builds what, and what waits for what.

`dotnet cairnel unbuilt` has every part that isn't in the game yet, with the number of its decision. `dotnet cairnel built 1014 <commit>` says that one is, and is for whoever checks the last piece of it. Once all of them are:

```
dotnet cairnel plan the-flood --close "It is in the game, without the boats, which nobody missed."
```

Say at the end what was agreed, which parts wait for the owner, and which are still to be written.
