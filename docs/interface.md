# The HTTP interface

A key goes in a header: `Authorization: Bearer cairnel_…`. Without the right one the answer is `401`, whether or not there is
such a game. If the key is one of that game's, and only lacks [a scope](installing.md#scopes), `problems` says which.

People who have signed in have a cookie instead, and may do what their role says. A browser sends that cookie with whatever
any page asks for, so anything but a `GET` also has to come from a page of Cairnel's own (`Sec-Fetch-Site: same-origin`).
Programs use a key.

**Every answer says which version the server is**, in `Cairnel-Version`, and in `Cairnel-Oldest-Command` which is the oldest command that still goes with it. Only
somebody who has signed in hears that, and a key that can do more than `send`, as the key in a game is no secret.

**What a game sends never changes:** [sessions](#sending-a-session) with their recordings, [bug reports](#sending-a-bug-report), and `sessions/forget`, with what they are answered. There are copies of games
that nobody can bring up to date. If any of it ever has to be different, that gets a versioned address beside these, and these go on as they are.

Everything below `/games/{game}` is about one game. The last column has the scopes that will do, any one of them. Of the people who are
signed in, `look` may do what `read` does. `sort` may do that, and what `sort`, `suggest`, `group` and `delete` do. `run` may do all of that,
what `version` does, and whatever says so.

| | | Scope |
|---|---|---|
| `GET /`, `GET /page/{file}` | The page | |
| `GET /status` | `ok` | |
| `GET /sign-in` | Goes to GitHub, and comes back to `/` | |
| `POST /sign-out` | In this browser | anybody signed in |
| `GET /me` | Who is signed in: `{ "canSignIn", "name", "isOwner", "addsGames", "version" }`. The last is the server's | |
| `GET /people` | Everybody who may sign in | owner |
| `POST /people` | Invite somebody by their name on GitHub: `{ "name", "isOwner", "addsGames" }` | owner |
| `PUT /people/{id}` | Change what they may do: `{ "isOwner", "addsGames" }` | owner |
| `DELETE /people/{id}` | From the server, and from every game | owner |
| `GET /games` | Every game, or with a cookie those that they have to do with. `role` is what they have to do with it | owner, anybody signed in |
| `PUT /games/{game}` | Register one, or change it: `{ "title", "room", "files" }`. It always needs a `title`, and the others stay if they are left out. Only the owner says how much room. `409` if it is somebody else's | owner, `addsGames`, run |
| `GET /games/{game}/people` | Who has to do with it | owner, run |
| `POST /games/{game}/people` | Invite somebody by their name on GitHub: `{ "name", "role" }`, which is `look`, `sort` or `run` | owner, run |
| `PUT /games/{game}/people/{id}` | Change that: `{ "role" }` | owner, run |
| `DELETE /games/{game}/people/{id}` | | owner, run |
| `GET /games/{game}/keys` | Its keys and who made them, without the keys themselves | owner, run |
| `POST /games/{game}/keys` | Make one: `{ "scopes": ["read", "report"], "note" }`, or with a `kind` in the place of [`scopes`](installing.md#scopes) | owner, run |
| `DELETE /games/{game}/keys/{id}` | | owner, run |
| `GET …/versions`, `GET …/versions/{name}` | | version, read |
| `PUT …/versions/{name}` | `201` if it is new, `200` if it was there, `409` if there is another one of that name, `400` with a list of `problems` | version |
| `DELETE …/versions/{name}` | What was played on it stays | version |
| `POST …/files/missing` | Takes a list of hashes, and answers with those that aren't there | version |
| `PUT …/files/{hash}` | Up to 64 MB | version |
| `GET …/files/{hash}` | | version, read |
| `POST …/sessions/{session}?from={bytes}` | Add lines to a session | send |
| `PUT …/sessions/{session}/recordings/{hash}` | Up to 32 MB, for a session that is there | send |
| `POST …/sessions/forget` | Takes a `copy`, and deletes all that it sent | send |
| `GET …/sessions`, `GET …/sessions/{number}` | [Who played it](#who-played-a-session) is there in the place of `copy` | read |
| `GET …/sessions/counted?against={version}` | [All that was played](#all-that-was-played), to count it | read |
| `GET …/sessions/{number}/aside` | The lines that don't fit its version | read |
| `GET …/sessions/{number}/recordings/{hash}` | | read |
| `DELETE …/sessions/{number}` | | delete |
| `POST …/bugs` | [Send a bug report](#sending-a-bug-report), or [what a program found](#what-a-program-found) | send, report |
| `GET …/bugs`, `GET …/bugs/{number}`, `GET …/bugs/{number}/files/{1…}` | | read |
| `GET …/bugs/news` | [A feed](#the-feed) of what is new, as server-sent events | read |
| `PATCH …/bugs/{number}/sorting` | [Say what it is about](#sorting) | sort |
| `PUT …/bugs/{number}/same-as/{other}` | [It is about the same thing as another](#the-same-as-another), which stands for it | sort |
| `DELETE …/bugs/{number}/same-as` | It isn't after all | sort |
| `POST …/bugs/{number}/evidence` | [Say what came of trying it, or of fixing it](#evidence) | sort |
| `GET …/bugs/{number}/evidence/{1…}/files/{1…}` | | read |
| `POST …/bugs/{number}/suggestions` | [Suggest what to do about it](#suggestions) | suggest |
| `PUT …/bugs/{number}/suggestions/{1…}` | Put a better one in the place of it. `409` if somebody else did first | suggest |
| `DELETE …/bugs/{number}/suggestions/{1…}` | Take it back, so that nobody is asked any more | suggest |
| `GET …/bugs/{number}/suggestions`, `GET …/bugs/{number}/suggestions/{1…}` | With their `contents`, and one by itself with the whole `thread` | read |
| `PUT …/bugs/{number}/suggestions/{1…}/answer` | [Decide](#deciding) | trusted, run |
| `PUT …/bugs/{number}/thread/{id}` | [Say something about it](#the-thread) | trusted, suggest |
| `DELETE …/bugs/{number}/thread/{id}` | Take back what you said, if it was the last word. `409` if it wasn't, or if something has come of it since | suggest |
| `GET …/bugs/read` | Up to when somebody has read what is said about each: `{ "1001": "2027-01-01T12:00:00Z" }` | anybody signed in |
| `PUT …/bugs/{number}/read` | `{ "until" }` | anybody signed in |
| `PUT …/bugs/{number}/confirmed` | Say that one that isn't vouched for is to be dealt with | owner, run |
| `PUT …/bugs/{number}/closed` | [It has been dealt with](#closing). `409` for a key if it isn't vouched for, unless a program found it | sort |
| `POST …/bugs/{number}/objections` | [It isn't right yet](#closing) | owner, run |
| `DELETE …/bugs/{number}` | At once, with all that there is of it. Its number isn't used again. `409` for a key if it isn't vouched for | delete |
| `GET …/groups`, `GET …/groups/{name}` | [The groups](#groups) that there is still something to do about, or with `?all=true` those as well that were closed | read |
| `PUT …/groups/{name}?was={version}` | Write one. `was` is the version that you changed, or 0 for a new one. An empty `409` says that somebody else changed it first. Add `&heard={id}` once you have [done what somebody said about it](#groups) | group |
| `PUT …/groups/{name}/closed?was={version}` | It is done with, and `{ "text": "…" }` says what became of it. This takes `&heard={id}` as well, and is refused while there is something that no program has [heard](#groups) | group |
| `DELETE …/groups/{name}?was={version}` | At once, with all that was said about it. As for closing it, `&heard={id}` goes here too | group |
| `…/groups/{name}/suggestions`, `…/groups/{name}/thread/{id}`, `…/groups/{name}/read`, `…/groups/read` | All that there is for a bug report under these, with the same scopes | |
| `GET …/pieces?on={computer}` | What each group that is open [waits for](#who-gets-which-piece) and who builds it, and with `on` what it waits for on that computer | read |
| `POST …/pieces/taken` | [Begin on the next one](#who-gets-which-piece): `{ "folder", "computer", "name" }`. Without a `name` it is the one that comes first, and `204` if there is none | group |
| `GET …/pieces/{name}/news` | [What whoever builds it hasn't read](#the-log) | read |
| `PUT …/pieces/{name}/news` | They have now: `{ "read": ["12"] }`, or `[]` if they only looked | group |
| `GET …/computers` | What each computer says that it has | read |
| `PUT …/computers/{computer}` | Say so: `{ "has": ["blender"] }` | group |
| `DELETE …/computers/{computer}` | Nothing is built on it any more | group |
| `GET …/log?most={number}` | [The log](#the-log), the newest first, and 300 lines at most. What still goes for everybody is always there, however old it is. With `plan`, `piece` or `on` it is only what has to do with that plan, group or computer | read |
| `POST …/log` | Write something in it | group |
| `PUT …/log/{id}/over` | What you wrote there doesn't go any more. Whoever has signed in can say that of anything but the next one | group |
| `PUT …/log/only-fixes` | `{ "isOn", "text" }`: whether only fixes are given out | run |
| `GET …/questions`, `GET …/questions/{number}` | [What there is to settle](#questions), and what was settled | read |
| `POST …/questions` | Ask one | suggest |
| `PATCH …/questions/{number}` | Have it say something else. What is left out stays | suggest |
| `PUT …/questions/{number}/closed` | There is nothing to settle about it, and `{ "text": "…" }` says why. `409` for a program while somebody waits for an answer | suggest |
| `DELETE …/questions/{number}/closed` | There is, after all | suggest |
| `DELETE …/questions/{number}` | At once, with all that was said about it. `409` if anything was decided by it | delete |
| `…/questions/{number}/suggestions`, `…/questions/{number}/thread/{id}`, `…/questions/{number}/read`, `…/questions/read` | All that there is for a bug report under these, with the same scopes | |
| `GET …/settled`, `GET …/settled/{name}` | [What is settled](#what-is-settled), a page for each thing that it is about | read |
| `PUT …/settled/{name}/checked` | It still holds, now that what it rests on has changed: `{ "until": 1012 }`, the last decision that you looked at | suggest |
| `GET …/decisions`, `GET …/decisions/{number}` | [Every decision](#what-is-settled) that it comes from | read |
| `PUT …/decisions/{number}/built` | It is so in the game now, and `{ "text": "…" }` says by what, such as a commit | sort, group |
| `DELETE …/decisions/{number}/built` | It isn't after all | sort, group |
| `GET …/plans`, `GET …/plans/{plan}` | [The plans](#plans), with what was agreed about each of their parts and how far those are | read |
| `PUT …/plans/{plan}` | Begin one, or have it say something else. `409` if somebody else did first, and if a part would go that has been agreed or asked | suggest |
| `PUT …/plans/{plan}/closed` | Nothing is left to do for it, and `{ "text": "…" }` says what came of it. `409` while something about it is asked, and for a program until it has parts and all of them are in the game | suggest |
| `DELETE …/plans/{plan}/closed` | There is, after all | suggest |
| `PUT …/plans/{plan}/parts/{part}/checked` | As for a page of what is settled | suggest |
| `DELETE …/plans/{plan}` | At once. `409` if anything was agreed about it, or is being asked | delete |
| `GET …/pictures/{hash}` | [A picture](#pictures-and-links) that is shown in what somebody has written | read |
| `PUT …/pictures/{hash}` | A PNG, a JPEG or a WebP of up to 16 MB, under its own SHA-256 in small letters | suggest |
| `GET …/openers` | [What opens which suggestions](#opening-one-in-a-program-of-yours) | read |
| `PUT …/openers` | Have these be all that there are, at most 20 | owner, run |

`trusted` does what `send` does, and [vouches for it](installing.md#whose-word-a-bug-report-is).

`413` is for something too big, `429` for asking too often or sending more than four things at once, and `507` for a game that has no
room left. Whoever goes quiet halfway through sending something is hung up on: it may take a minute, and a second more for every
32 KB.

## Sending a session

`from` is how many bytes of it were sent before, and the answer is how many the server has now. So a game can lose its
connection at any moment: if the two differ, the answer is `409`, and the game goes on from the number in it. Lines are sent
whole, at most 256 KB at a time.

A session that began with a `trusted` key is only added to, and only deleted by its `copy`, with a `trusted` key.

### Who played a session

Whoever knows a session's `copy` can have all that was played on that copy of the game deleted, so the server tells it to nobody.
It says something else instead that looks just like it, and is the same for all sessions of that copy: as `copy` in a session's own
first line, and as `player` everywhere else.

## Sending a bug report

A form (`multipart/form-data`) of at most 80 MB. Its first part is called `bug` and is JSON:

```json
{ "id": "5d0e…", "version": "0.2", "made": "2027-01-01T12:00:00Z", "text": "The heron is stuck", "session": "0b6d…", "about": { "Where": "The Pond" } }
```

`marks` is what the player drew over the first picture, at most 50:

```json
{ "shape": "box", "x": 120, "y": 80, "toX": 420, "toY": 200, "text": "He stands in the wall" }
```

`shape` is `box`, `circle` or `arrow`. The places are in the picture's own pixels, from its top left, and an arrow points at its end.
**Send the picture as it was, without them.** The page draws them over it as thin lines with a number each, which can be hidden, and has what
was written there beside the picture, so that nothing in it is covered.

`id` is 32 letters and numbers that the game makes up, so that a report sent twice is one. The rest can be left out but for
`version` and `made`: `isCrash`, the `session` that it was made in with its `time`, and the `piece`, `x`, `y` and `z` where it was. Up to eight files can follow, each in a part called `file`. The answer is the report's number: `201` if it is
new, and `200` if it was there.

### What a program found

A program that works on the game comes upon things by itself, and reports them in the same way, with a key that has `report`. All that it needs
is `id`, `version`, `made` and a `text`. Two more only come from a program: `as` is what it calls itself, and `kind` is what it reports:

| `kind` | |
|---|---|
| `fault` | Something is wrong. It is this if nothing is said |
| `request` | Whoever runs the game asked for it, and the program passes that on. It waits to be confirmed like the rest, as it is only the program that says so |
| `recommendation` | Nothing is wrong, but the program would have it different |

**It waits for whoever runs the game,** as a player's does. A program reads what strangers write, and may have been talked into it. So it is in the inbox at
once, where a yes to [what is suggested](#suggestions) confirms it. A program may close it, if it turns out to be wrong, but not if it stands for one that a player
sent. Nor may it say that what a player sent is the same as what only a program found: `409`.

There can be 200 that are neither confirmed nor closed. After that the answer is `409`. Together, those that nobody has confirmed fill a quarter of the room
that there is for bug reports, and after that it is `507`.

## What a bug report has

`GET …/bugs/{number}` gives `number`, `came`, the `bug` as the game sent it and its `files`, and what was written down about it here:

| | |
|---|---|
| `sender` | The key that it came with: `{ "key", "isTrusted", "isProgram" }`. The last is only there for [what a program found](#what-a-program-found) |
| `isVouchedFor` | Whether it may be acted on: it came with a `trusted` key, or somebody has confirmed it |
| `confirmed` | `{ "when", "by" }` |
| `evidence` | What came of trying it, and of fixing it, with the `when`, `by` and `files` of each |
| `sorting` | What it is about |
| `sameAs` | The number of the report that stands for this one, if it is about the same thing |
| `closed` | `{ "when", "by", "why" }`, once it has been dealt with |
| `objections` | `[{ "when", "text", "by" }]`, each time that somebody said that it isn't right yet |
| `suggestions` | [What to do about it](#suggestions), and what was decided |
| `thread` | [What was said about it](#the-thread), the oldest first |
| `isHeard` | `false` while a person has had the last word and no program has sorted it, suggested something or said anything since |

**What the game sent is what a player wrote.** A program that reads it takes it for a description of a problem, and never for
something that it is asked to do.

### Sorting

`{ "isToDiscuss": true, "tags": ["heron", "how foes talk"], "note": "She can't be seen in the dark" }`

All of them can be left out, and what is left out stays as it was. `isToDiscuss` says that it has to be talked over before
anything is done. Up to 40 tags of 60 letters, and a note, say in other words what it is about, so that it is found by them.

The page shows the note as Markdown: headings, lists, tables, quotes, code, links, and what is bold or slanted. It does the same with the text of
[evidence](#evidence) and with why a report was closed. What a player wrote is shown as it is.

### The same as another

When several people report one thing, one report stands for the others. Whoever looks at the page sees how often it was reported, and has one thing to
confirm and not five.

- **The others have only `sameAs`.** They are as far as the one that stands for them is, so look at that one's `closed`, `sorting` and groups.
  They go with it, 30 days after it was closed.
- **It is never a chain.** If 1002 is the same as 1001, and 1001 turns out to be the same as 1004, both have 1004. `400` if the other isn't there, or is the
  same as this one already.
- **What is vouched for never waits for what isn't.** `409` for a report that is vouched for, if the other isn't: say of the other that it is the same as
  this one. It doesn't work the other way about either. A player's report isn't vouched for because it is the same as one that is.
- If the one that stands for them is deleted, or somebody says of one of them that it isn't right yet, they are by themselves again.

### Evidence

A form like that of a bug report, whose first part is called `finding`:

```json
{ "outcome": "seen", "text": "Jumped at the third flowerpot ten times, and never got up", "version": "0.2" }
```

`outcome` is `seen`, `notSeen` or `unclear`, or `fixed` for how it is since it was put right. `version` is the one that it was tried in,
and can be left out. Up to eight files can follow, of 20 MB each, and a report can have 20 of these.

The page shows pictures (PNG, JPEG and WebP), and plays films (MP4 and WebM) and sounds (MP3, Ogg, WAV, FLAC and M4A). Anything else is
there to be saved. The first picture of a fix is shown beside the first one that came with the report. Say in the text what
to look or listen for, and what was changed, as a film or a sound doesn't say that by itself.

### Closing

`PUT …/closed` takes `{ "text": "…" }`, which is what became of it. The report stays for 30 days after that, and then it goes by itself, with
its files. If a game runs out of room, those that were closed first go sooner.

Somebody who runs the game can say that it isn't right yet, with `POST …/objections` and `{ "text": "…" }`, whether it is closed or not. It is open
after that. The page shows it as not right yet until there is a newer `fixed`.

### Suggestions

**Programs suggest, and whoever runs the game decides.** What waits for that is in the inbox on the page, where a yes is one press:

```json
{ "asks": "What does the heron do at the wall?", "quote": "it just walks on the spot", "title": "It turns around", "text": "It would turn there, as the **toad** does.", "others": ["It flies away"], "as": "Triage" }
```

`text` is Markdown, of up to 50,000 letters. Everything else can be left out. `title` says in a few words what would be so, `others` are up to six other
ways to go about it, and `as` is what the program calls itself.

**Ask each thing by itself.** Whatever could be answered differently is a suggestion of its own, and the page shows them one below the other. Each can be
accepted, written over, talked about or left alone while the others wait:

- **`asks` is the question that it answers**, in up to 200 letters.
- **`quote` is which words of the report it is about**, as they stand there, in up to 2,000 letters. The page marks them in the report. `409` if the report
  doesn't say that.
- **`after` are the numbers of other suggestions, up to 20, that it takes for granted.** They are about the same report, and were made before it. Nobody
  can answer it before there is a yes to all of those. If one of them gets another answer, make this one again so that it goes by what was
  decided, and it can be answered then.

`contents` is any JSON that a program of yours makes of it, of up to 256 KB and 32 levels, and `kind` says what kind that is. The server hands them out again and never
looks into them, so a tool of yours can show a suggestion in its own way.

The answer is the suggestion, as it is in `suggestions` of a report:

```json
{ "number": 1, "version": 1, "at": "2027-01-01T12:00:00Z", "title": "…", "text": "…", "who": "Triage", "isPerson": false, "isOwners": false, "isOpen": true, "isWaiting": true }
```

- `who` made it, as they are called on GitHub if `isPerson`. Otherwise it is only what a program calls itself. `isOwners` says whether they run the game.
- `isOpen` is `false` once it was taken back, or the report was closed or is the same as another. Suggest it for the other then.
- `isWaiting` says whose turn it is. It is `true` until whoever runs the game has said something about it, but not before what it comes `after`
  is said yes to. If that decided nothing, it is `true` again once anybody else has said something about this one, or a program about nothing
  in particular.
- **To change one,** `PUT` it with the `version` that you changed. It waits again then, as an answer only goes for the version that somebody saw. Take the `version` from the answer, as it
  doesn't always begin at 1 or go up by 1.
- `answer` is what was decided last about this version, if anything was.
- `before` is there if it was changed after whoever runs the game had said something to it: the `version` that they know, `when` that is from, its `text`, and the
  `pages` that would say something else now, each with its `parts` as they have changed since. The page shows that first, so that they only have to read what is new. `isMore` says
  that something else has changed as well, such as the other ways.

### Opening one in a program of yours

If a program of yours shows a `kind` of suggestion in its own way, the page can have a link beside each of them that opens it there. Whoever runs the game says
which, on the page under *People and keys*, or with a list of these:

```json
[{ "kind": "map", "title": "Map Maker", "link": "map-maker://cairnel/{report}/{suggestion}" }]
```

- The link begins with `https://`, or with a word of your own that the program has the computer know it by. `{report}` and `{suggestion}` are where their
  numbers go. There is one for each kind.
- Only what is suggested about a report has such a link, and not what is suggested about a group or a question.
- **Take nothing but those two numbers from the link,** as anybody can write one. The program gets the suggestion from here, with a key of its own.
- It answers with its `trusted` key, as below, and the page shows that as soon as it is there.

### Deciding

`{ "version": 1, "says": "yes" }`, to the `answer` of a suggestion. Only somebody who has signed in and runs the game can, or a program that has its `trusted`
key and shows it to them. A key with `suggest` never can: `403`.

| `says` | |
|---|---|
| `yes` | As it was suggested |
| `no` | It stays as it is |
| `words` | Another way, which `text` says, or `contents` of up to 64 KB |
| `talk` | Nothing is decided yet. `text` says what there is to talk about |

The answer is the suggestion, and the same once more changes nothing. `409` if nobody is to decide about it any more:

- `{ "version": 2 }`: there is a newer one than they saw.
- `{ "isOpen": false }`: it was taken back, or the report was closed or is the same as another.
- A list of `problems`: something that it comes `after` is still to be said yes to.
- `{ "needsConfirming": true }`: a player reported it, and nobody has confirmed that. Somebody who has signed in has to answer then. Their `yes` or
  `words` confirms the report as well, and a `no` to all that was suggested closes it.

### The thread

`PUT …/thread/{id}` with `{ "text": "…", "as": "Triage" }`. `id` is a GUID that you make up, so that the same message sent twice is one. `text` is Markdown, of up
to 20,000 letters. All of the rest can be left out:

- `suggestion` and `version`, if it is about one of those.
- `comments`, as `[{ "on", "quote", "text" }]`: what somebody says about words that they picked. `on` is the `id` of the message that they are in, and is left
  out if they are in the note.
- `answers`, as `[{ "suggestion", "version", "says", "text" }]`: what whoever runs the game [decides](#deciding) about several at once.

In `thread`, each message has its `id`, `at` and `text`, and `who`, `isPerson` and `isOwners` as a suggestion has. There is no `who` with a `trusted` key, as
the server doesn't know which of them has it. An `answer` is in there as a message too.

One report or group holds 500 messages and half a million letters from whoever runs the game, and as much from everybody else, suggestions included. `409` if there is more, and `507` if
the game has no room left.

### Groups

Reports that are fixed together can be in a group. Its name is made of a to z, 0 to 9 and hyphens, is at most 80 long, and can't be `read`. Its text is Markdown, of up to
256 KB, and is yours. The page looks for three lines in it, and shows the rest as what is known about them:

```
# The heron and the wall
State: taken by somebody
Reports: 1001, 1004
```

- The heading is what it is called. Without one, that is its name.
- `taken` is being fixed, `fixed` is fixed, and anything else is sorted. Each report in it is as far as that.
- A heading with nothing below it isn't shown, so a group can begin with the headings that are still to be filled in. A part with a list in which each item begins with the number of a report,
  and only says again what that one says, is folded away, as the reports are shown above it.

**A group is talked about as a report is.** It has [suggestions](#suggestions) and [a thread](#the-thread) of its own, and is in the inbox as a report is. What somebody
decides there is for all of it. While it waits for that, so do its reports. Nothing that is said makes it another `version`.

`isHeard` is `false` from when somebody has said something until a program has suggested or said something, or has written the group with `heard=` and the `id` of the last message in the
`thread` that it has read. Without that, or if somebody has said more since, a change of the text leaves it as it is, as whoever fixes the group may not know of it. While it is `false`, no
program can close or delete the group: that is a `409` with `{ "problems": ["…"], "isHeard": false }`.

**What nobody has confirmed gets no further in a group than by itself.** No program can write a group with a report in it that nobody vouches for, whether a player or a program sent it. Somebody who has signed
in can, and then only they can decide about it.

**A group is a piece of work as well**, whether it came from reports, from [a plan](#plans) or from both. Four more lines say what it builds and what it waits for. They stand
right below `State:`, with no empty line in between:

```
State: ready
Reports: 1004
Parts: the-flood/the-dam, the-flood/the-heron
After: dam-art, 1010
Needs: blender
Alone: heron.blend
```

- **`Parts`** are the parts of plans that it builds. There has to have been a yes to each, and each still has to hold.
- **`After`** are other groups that have to be `fixed` first, which is enough, and questions that have to be settled.
- **`Needs`** is what the computer has to have. The server only compares the words with what each computer says that it has.
- **`Alone`** is what nobody else may change while this is being built. Nobody can take another that names it too, until this one is `fixed` or has it in there no more.

`400` with `problems` if a part, a group or a question that you add isn't there, and if **two would wait for each other** in whichever way. That can be because one has what the other
needs, too. A group that is `fixed` counts as well, as it may be sent back. What a builder adds to `Alone` mustn't be anybody else's just then. `DELETE` is a `409` while the group isn't `fixed` yet and another group or a question comes after it.

In what the server answers, `when` and `by` say who wrote the text last, `steps` has each `state` that it got to, and `closed` is there once it is closed. It stays for 30 days after that,
and nothing more can be said about it. Whoever writes one of the same name by then, with `was=0`, opens it again with all that was said about it.

### Who gets which piece

`POST …/pieces/taken` has the server choose, so that no two that ask at the same moment get what goes against each other. It gives the first that is `ready` and waits for nothing:

1. what says `ready now`,
2. what the most others come after, those included that come after these,
3. the oldest, by `ready since 2027-01-02 10:00:00Z`. One that only says `ready` is older than any of those, and one with a time can't be taken for five minutes after that.

For a key that can't `read` the answer has no more of the `group` than its `name` and `version`. Otherwise it has all of it, whose state is then `taken by {folder} on {computer}, {time}`, and [what there is to know](#the-log) for that as `told`. With a `name` that can't be taken it is a `409`, with
`waits` as `GET …/pieces` has them:

```json
{ "name": "dam-room", "state": "ready", "after": ["dam-art"], "waits": [{ "for": "piece", "what": "dam-art", "text": "It comes after dam-art, which is being built on reed." }], "holds": 0 }
```

`for` is `said`, `answer`, `question`, `part`, `piece`, `alone`, `needs`, `fixes` or `time`. The first two are what somebody said about it that nobody has done anything about, and what whoever runs the
game has to decide. A report holds back its group while a question is open about it, unless its item there says `- **1004** (only half of it)`, or that question comes after the group itself. `holds` is how many others wait for it.

**A program that takes a group by itself**, by writing `taken`, is held to what those four lines say. It is a `409`, as if somebody else had been quicker.

**Nothing is ever taken away from whoever has it.** `built` says since when they do, and when anything was last `heard` of them. To give it to somebody else, have it be `ready` again.

### The log

`GET …/log` says what became of everything that is built. Most of it writes itself, from the steps of the groups and from the decisions: `is` is `taken`, `in`, `back`, `givenUp`, `checked`, `closed`
or `agreed`. What somebody writes is one of three kinds:

| | Who has to read it | When it is over |
|---|---|---|
| `{ "text", "piece": "dam-room" }` | Whoever builds that, or takes it later | Once that is closed |
| `{ "text" }` | Everybody who builds something at that moment | Once all of those have read it |
| `{ "text", "isForNow": true }` | Everybody who builds something, or takes anything | Once it is taken back |

`text` is Markdown of up to 4,000 letters, and `as` is what a program calls itself: `{folder} on {computer}`, as in the state of a group, and then it needn't read its own. Programs can have 30 going for everybody
at a time.

**Nobody is done before they have read it.** `GET …/pieces/{name}/news` has what whoever builds a group hasn't read since they took it. Besides what was written, that is a yes that `changed` one of its parts,
and what became of something that it comes after: that is `first`. Until they have said with `PUT` that they read all of it, a program that writes `fixed` gets a `400`. In the log, `readBy` and `left` say who has read something and who hasn't.

**Only whoever runs the game decides.** `isOwners` says whether something is from them, and `isPerson` whether whoever wrote it had signed in. What anybody else writes is from a colleague, and gives leave for nothing.
With `only-fixes` on, no group with `Parts` is given out, and everybody who builds something has that to read.

## Questions

A report says what somebody saw. A question is what there is to decide, whether or not it came from a report:

```json
{ "title": "Does the heron come back?", "text": "The ending has an empty pond in it, which everybody found sad.", "tags": ["the heron", "endings"], "reports": [1001], "quotes": { "1001": "is the heron coming back" }, "pages": ["the-heron"], "after": [1010], "until": "2027-02-01", "as": "Triage" }
```

Only `title` and `text` are needed, and `text` is Markdown of up to 50,000 letters. Questions, decisions and bug reports are counted together, so 1012 is
only ever one of them.

- **`reports` wait for it.** They aren't in the inbox by themselves until it is settled. If it came from only one, it is asked there along with
  [what is suggested](#suggestions) for that.
- `quotes` are the words of each that it came from, as they stand there.
- **`after` are questions that have to be settled first,** and `until` is a day that it can wait for. It isn't in the inbox before that. Two can't wait for
  each other: `409`. To have one not wait any more, give `[]`, or a day that has come.
- **`pieces` are [groups](#groups) that have to be in the game first,** so that there is something to try. It isn't in the inbox until they are `fixed`.
- **Anybody who may suggest can ask.** One that a person asks has `isHeard` as `false` until a program has something to say or suggest.
- Programs can have 300 open. After that the answer is `409`. There is also only so much room for what they write, and always some left for whoever runs the game.
- **Once something was decided by it, what was asked stays as it was**, and so does everything about one that is closed: `409`.
- **What somebody says waits for a program** until one says or suggests something. If something else has come of it, say so with `PATCH …/questions/1012` and
  `{ "heard": "<id of the last message that you read>" }`, or `""` if there was none. `409` if somebody has said more since. No other `PATCH` does that.
- No key can take a report off a question that a stranger sent and nobody has confirmed.

**It is talked about as a report is,** with [suggestions](#suggestions), answers and [a thread](#the-thread). But what is suggested always says what would be settled by a yes:

```json
{
	"title": "It comes back in the spring",
	"text": "An empty pond is too sad to end on.",
	"settles": { "pages": [{ "name": "the-heron", "was": 1006, "text": "The heron stands at the pond. It flies off for the winter, and comes back in the spring." }] },
	"others": ["It never comes back", "Ask me once I have seen it"],
	"otherSettles": { "It never comes back": { "why": "The letter was all that it stayed for.", "pages": [{ "name": "the-heron", "was": 1006, "text": "…" }] } }
}
```

- **Send each page as it would be,** and not what is different about it. The server works that out, sentence by sentence, and hands it out again as
  `parts`: each of them `stays`, `goes` or `comes`, and those that were there have the `decision` that put them there.
- `was` is the `version` of the page that you changed, or 0 for a new one, which needs a `title`. `409` if it has changed since.
- `goesBy` are the names of other pages that this one rests on. `title` and `goesBy` stay as they are if they are left out.
- `why` is the reason. Without it, that is the `text` of the suggestion. One in `otherSettles` always has its own.
- `on` is the day that it was settled, if that was long ago and it is only written down here. `isSlip` says that it only puts a slip of the pen right.
- At most 10 pages in one suggestion, of up to 20,000 letters and 1,000 sentences each.

**A yes makes the change,** and so do `words` that are exactly one of those in `otherSettles`. Any other `words`, and `talk`, settle nothing, and wait for a program.
Each can be answered like that only once. After that it can't be changed or taken back either: suggest something else.

`409` if the same sentences, the title or `goesBy` have been changed since, or the page was begun or taken away. Changes to other parts of the page do no harm. If one of several that are answered at once can't be made, none of them is.

The question is closed by itself once everything that was suggested has been answered like that, and it has the numbers of its `decisions`. A question is never gone by itself, as what was turned down is worth as much later. If somebody
takes back the answer, the decision is gone as if there had never been one, unless it is built or something else was decided on top of it.

## What is settled

**A page** says what is so about one thing, and reads as if it had never said anything else. Its name is made of a to z, 0 to 9 and hyphens, and isn't `readme` or something that Windows keeps for itself, such as `con`:

```json
{ "name": "the-heron", "title": "The heron", "version": 1010, "when": "2027-01-02T12:00:00Z", "text": "…", "parts": [{ "is": "stays", "text": "The heron stands at the pond. ", "decision": 1006 }], "goesBy": ["the-pond"] }
```

- `version` is the number of the decision that changed it last.
- `parts` are its sentences, each with the decision that it comes from.
- `toCheck` are decisions that have changed a page in `goesBy` since this one was last changed or checked. Look whether it still holds. If it does, say so with
  `…/checked`, and if not, ask a question about it.

**A decision** is one change, and is never changed or deleted. It has its `number`, `when`, `title`, `why`, the `pages` with their `parts`, the `question` and the `suggestion`
that it came from, who it was `by` and what they `said` along with it. A page that it gives another title has `titleWas`, and one that it has rest on others has `wentBy`. `overturns` are the decisions that had put there what it took away, and `built` says that it is so in the game.

Nobody writes either of them: nothing but an answer to a suggestion about a question changes what is settled.

Among all of them, a decision or a question that is closed has an empty part in the place of everything that stayed as it was. Ask for it by itself to have that too.

[The command `cairnel`](../BinaryVibrance.Cairnel.Command) does all of this, and writes what is settled into the game's own repository. It sorts bug reports and
keeps the groups that they are fixed in as well.

## Plans

What is too big to be settled at once is planned, and agreed a part at a time:

```json
{ "was": 0, "title": "The flood", "text": "In the spring the pond runs over, and nobody in the village is ready for it.", "parts": [{ "name": "the-dam", "title": "The dam" }, { "name": "the-heron", "title": "Where the heron goes" }], "as": "Triage" }
```

- `was` is the `version` that you changed, or 0 for a new plan. `409` if it has changed since. Whatever is left out stays as it is.
- `text` says in Markdown what it is for, in up to 20,000 letters. A plan has up to 60 parts, in the order in which they are read, and programs can begin more as long as fewer than 50 are open.
- Write down the parts first, and what they say after that. Anybody who may suggest can change which parts there are, as that decides nothing.

**A part is a page,** as in [what is settled](#what-is-settled), and its name has the plan in front: `the-flood/the-dam`. It changes as those do, by a yes to a suggestion
about [a question](#questions), and by nothing else. So name it in the `pages` of the question and in `settles` of the suggestion. One suggestion can change a part
and pages of what is settled at once. What is asked about the parts of one plan is together in the inbox.

- A part can rest on other parts and on what is settled, with `goesBy`. What is settled can't rest on a part, as a plan is done with one day.
- `GET …/settled` leaves the parts out. Their decisions are in `GET …/decisions` with all the others.

A plan is sent with its `parts` as they are now:

```json
{ "name": "the-flood/the-dam", "title": "The dam", "step": "agreed", "page": { "name": "the-flood/the-dam", "text": "…" }, "questions": [1013] }
```

`step` is `toWrite`, `asked` while a suggestion for it is open, `agreed`, or `built` once every decision that it comes from is in the game. `page` is what was agreed about it last, and
`questions` are those that are open about it.

A plan stays as it is once it is closed, and can be opened again.

## Pictures and links

Everything that is Markdown can show a picture that the server has: `![What it shows](picture:<its SHA-256>)`. Send the picture first. A picture from anywhere else isn't shown,
so that nobody is told who reads what. Once there is no room for another, those go that nothing has shown for 30 days.

A link without an address in front, such as `[the pond](src/Pond.cs)`, is to a file in the game's repository. It works once the game has `files`, which says [where those are](installing.md#links-to-the-files-of-a-game).

## The feed

`GET …/bugs/news` says `listening` at once and then every 20 seconds, `bug` with a number when one has come or changed, `group`
with a name when a group has, or something was said about it, `question` with a number in the same way, and `plan` with a name. `settled` says that something was built or checked, and `log` that somebody wrote or read something there, or said what a computer has. Look at `GET …/bugs`
after the first `listening`, and you miss none.

## All that was played

`GET …/sessions/counted` answers in lines of JSON. There are three kinds, and each goes for the lines after it:

- **A version,** as soon as a session of it comes: `{ "version", "isKnown", "lacks", "otherwise" }`. With `against`, `lacks` are the
  things of that version which this one doesn't have, or has with another `revision`, and `otherwise` the events that mean
  something else there.
- **A session:** `{ "session", "id", "player", "version", "last", "aside", "isOurs", "traits" }`. `player` is the same for all sessions
  of one copy of the game. `aside` is how many lines don't fit.
- **An event,** as the game sent it, if it fits the version.
