# The HTTP interface

A key goes in a header: `Authorization: Bearer cairnel_…`. Without the right one the answer is `401`, whether or not there is
such a game.

People who have signed in have a cookie instead, and may do what their role says. A browser sends that cookie with whatever
any page asks for, so anything but a `GET` also has to come from a page of Cairnel's own (`Sec-Fetch-Site: same-origin`).
Programs use a key.

Everything below `/games/{game}` is about one game. Of the people who are signed in, `look` may do what a `read` key does,
`sort` what a `work` key does, and `run` that, what a `version` key does, and whatever says so.

| | | Key |
|---|---|---|
| `GET /`, `GET /page/{file}` | The page | |
| `GET /status` | `ok` | |
| `GET /sign-in` | Goes to GitHub, and comes back to `/` | |
| `POST /sign-out` | In this browser | anybody signed in |
| `GET /me` | Who is signed in: `{ "canSignIn", "name", "isOwner", "addsGames" }` | |
| `GET /people` | Everybody who may sign in | owner |
| `POST /people` | Invite somebody by their name on GitHub: `{ "name", "isOwner", "addsGames" }` | owner |
| `PUT /people/{id}` | Change what they may do: `{ "isOwner", "addsGames" }` | owner |
| `DELETE /people/{id}` | From the server, and from every game | owner |
| `GET /games` | Every game, or with a cookie those that they have to do with. `role` is what they have to do with it | owner, anybody signed in |
| `PUT /games/{game}` | Register one, or change it: `{ "title", "room" }`. Only the owner says how much room. `409` if it is somebody else's | owner, `addsGames`, run |
| `GET /games/{game}/people` | Who has to do with it | owner, run |
| `POST /games/{game}/people` | Invite somebody by their name on GitHub: `{ "name", "role" }`, which is `look`, `sort` or `run` | owner, run |
| `PUT /games/{game}/people/{id}` | Change that: `{ "role" }` | owner, run |
| `DELETE /games/{game}/people/{id}` | | owner, run |
| `GET /games/{game}/keys` | Its keys and who made them, without the keys themselves | owner, run |
| `POST /games/{game}/keys` | Make one: `{ "kind", "note" }` | owner, run |
| `DELETE /games/{game}/keys/{id}` | | owner, run |
| `GET …/versions`, `GET …/versions/{name}` | | version, read, work |
| `PUT …/versions/{name}` | `201` if it is new, `200` if it was there, `409` if there is another one of that name, `400` with a list of `problems` | version |
| `DELETE …/versions/{name}` | What was played on it stays | version |
| `POST …/files/missing` | Takes a list of hashes, and answers with those that aren't there | version |
| `PUT …/files/{hash}` | Up to 64 MB | version |
| `GET …/files/{hash}` | | version, read, work |
| `POST …/sessions/{session}?from={bytes}` | Add lines to a session | send |
| `PUT …/sessions/{session}/recordings/{hash}` | Up to 32 MB, for a session that is there | send |
| `POST …/sessions/forget` | Takes a `copy`, and deletes all that it sent | send |
| `GET …/sessions`, `GET …/sessions/{number}` | [Who played it](#who-played-a-session) is there in the place of `copy` | read, work |
| `GET …/sessions/counted?against={version}` | [All that was played](#all-that-was-played), to count it | read, work |
| `GET …/sessions/{number}/aside` | The lines that don't fit its version | read, work |
| `GET …/sessions/{number}/recordings/{hash}` | | read, work |
| `DELETE …/sessions/{number}` | | work |
| `POST …/bugs` | [Send a bug report](#sending-a-bug-report) | send |
| `GET …/bugs`, `GET …/bugs/{number}`, `GET …/bugs/{number}/files/{1…}` | | read, work |
| `GET …/bugs/news` | [A feed](#the-feed) of what is new, as server-sent events | read, work |
| `PATCH …/bugs/{number}/sorting` | [Say what it is about](#sorting) | work |
| `PUT …/bugs/{number}/same-as/{other}` | [It is about the same thing as another](#the-same-as-another), which stands for it | work |
| `DELETE …/bugs/{number}/same-as` | It isn't after all | work |
| `POST …/bugs/{number}/evidence` | [Say what came of trying it, or of fixing it](#evidence) | work |
| `GET …/bugs/{number}/evidence/{1…}/files/{1…}` | | read, work |
| `PUT …/bugs/{number}/confirmed` | Say that one that isn't vouched for is to be dealt with | owner, run |
| `PUT …/bugs/{number}/closed` | [It has been dealt with](#closing). `409` for a key if it isn't vouched for | work |
| `POST …/bugs/{number}/objections` | [It isn't right yet](#closing) | owner, run |
| `DELETE …/bugs/{number}` | At once, with all that there is of it. Its number isn't used again. `409` for a key if it isn't vouched for | work |
| `GET …/groups` | | read, work |
| `PUT …/groups/{name}?was={version}` | Write one. `was` is the version that you changed, or 0 for a new one. `409` if somebody else changed it first | work |
| `DELETE …/groups/{name}?was={version}` | | work |

A `trusted` key does what a `send` key does, and [vouches for it](installing.md#whose-word-a-bug-report-is).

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

## What a bug report has

`GET …/bugs/{number}` gives `number`, `came`, the `bug` as the game sent it and its `files`, and what was written down about it here:

| | |
|---|---|
| `sender` | The key that it came with: `{ "key", "isTrusted" }` |
| `isVouchedFor` | Whether it may be acted on: it came with a `trusted` key, or somebody has confirmed it |
| `confirmed` | `{ "when", "by" }` |
| `evidence` | What came of trying it, and of fixing it, with the `when`, `by` and `files` of each |
| `sorting` | What it is about |
| `sameAs` | The number of the report that stands for this one, if it is about the same thing |
| `closed` | `{ "when", "by", "why" }`, once it has been dealt with |
| `objections` | `[{ "when", "text", "by" }]`, each time that somebody said that it isn't right yet |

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

### Groups

The text of a group is yours. The page looks for two lines in it, and shows by them how far each report is:

```
State: taken by somebody
Reports: 1001, 1004
```

`taken` is being fixed, `fixed` is fixed, and anything else is sorted.

## The feed

`GET …/bugs/news` says `listening` at once and then every 20 seconds, `bug` with a number when one has come or changed, and `group`
with a name when a group has. Look at `GET …/bugs` after the first `listening`, and you miss none.

## All that was played

`GET …/sessions/counted` answers in lines of JSON. There are three kinds, and each goes for the lines after it:

- **A version,** as soon as a session of it comes: `{ "version", "isKnown", "lacks", "otherwise" }`. With `against`, `lacks` are the
  things of that version which this one doesn't have, or has with another `revision`, and `otherwise` the events that mean
  something else there.
- **A session:** `{ "session", "id", "player", "version", "last", "aside", "isOurs", "traits" }`. `player` is the same for all sessions
  of one copy of the game. `aside` is how many lines don't fit.
- **An event,** as the game sent it, if it fits the version.
