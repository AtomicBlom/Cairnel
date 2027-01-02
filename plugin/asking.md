# Asking in a way that a yes answers

Whoever runs the game goes through what is suggested on Cairnel's page, often on a phone. There they accept it, pick another way, write over it or talk about it. So **say what you would do**, and have them answer that.

**Ask each thing that a report leaves open by itself.** They are shown one below the other, and none waits for the others. Go through what was written, sentence by sentence: each has come to something that you found out, to a suggestion, or to a question.

```
dotnet cairnel suggest 1001 "It turns around" wall.md --asks "What does the heron do at the wall?" --quote "it just walks on the spot" --or "It flies away" --as Triage
dotnet cairnel suggest 1001 "To the left" left.md --asks "Which way does it turn?" --after 1 --as Triage
```

- **The title is what would be so after a yes**, in a few words, such as "The heron turns around at the wall". It isn't a question, and not a heading.
- **The file says what that means in the game and why you would do it**, in a few sentences. It makes sense by itself, to somebody who doesn't remember the report.
- **One thing in each.** What could be answered differently is another suggestion.
- **`--asks` is the question, as somebody would say it**, and the title is the answer that you would give. What leaves only one thing open needs none.
- **`--quote` is which words of the report it is about**, letter for letter. The page marks them there, so that they see what each is about and that nothing was left out.
- **What goes by a yes to another comes `--after` that one**, or several: `--after 1,2`. They can't answer it before. If they say anything else to the first, `next` says that it is to be made again. Do that by what they said.
- **`--or` is for what else they may well want**, two or three at most.
- **A no leaves the game as it is**, so what you suggest first always changes something. That it stays as it is can be an `--or`.
- **For a fault, the title is that it is gone**, and how to go about it is in the file. A no to one way of mending it would otherwise throw the fault out as well.
- **Something that only they can know isn't a suggestion.** Ask a question without one.
- **Then leave it.** Don't ask the same in chat, and don't ask twice. What they said no to isn't suggested again in other words.

- **Show what is hard to say.** `![The wall, with the gap](wall.png)` in any of these files sends the picture along that is beside the file, or in a folder there. They are often on a phone, so one picture of what matters beats three of everything.
- **Name a file of the game as a link**, from the top of its repository: `[the pond](src/Pond.cs)`.

`suggest 1001` adds a suggestion, each time. `suggest 1001/1` has a better one in the place of the first, with the same question and words unless you give others. They are shown what is new in it since they said something, so **leave everything else letter for letter as it was**. `--as` is what you call yourself to them.

## For a question, it is the page itself

What is settled is kept in pages, each about one thing. Get the page, change it, and suggest that:

```
dotnet cairnel decided heron pond
dotnet cairnel page the-heron captures/heron.md
dotnet cairnel suggest 1009 "It comes back in the spring" captures/why.md captures/heron.md --or "It never comes back" --as Triage
```

- `page` writes the file. Its text goes below the second `---`. Above that stand its `title`, which every page needs, `was`, which you leave as it is, and
  `goes by`, for the names of other pages that it rests on. If one of those changes later, somebody is asked whether this still holds.
- **Look first at what was decided before**, and at what was dropped for it.
- A page says what is so in a few sentences, **as if it had never been any different**. Nothing in it says that something has changed.
- **Change only what would be different**, and leave every other sentence letter for letter as it is, as each knows who decided it.
- It has what was decided, and no more: not how that is built, and not all that is known.
- The first file is why, and stays beside the decision for good.
- An `--or` with a file for why and then the pages behind it needs only a yes as well. Without any, that answer comes back to you.
- `--on 2026-12-31` is for what was settled then, and only has to be written down.
