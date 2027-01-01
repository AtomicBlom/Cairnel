# What a version and a session hold

[The example](example) is a whole one of each, for a made-up game. The tests upload it just as it is.

## A version

`PUT /games/{game}/versions/{name}` takes JSON with these in it. All of them can be left out.

| | |
|---|---|
| `commit`, `previous` | What it was made from, and the name of the version before it |
| `changes` | What has changed since then: a list of `{ "commit", "title" }` |
| `things` | The hash of the file that lists everything there is to get to |
| `maps` | A list of `{ "name", "title", "file" }`, where the file is a hash |
| `events` | What the game records |
| `traits` | What can be so while somebody plays |
| `reports` | What to ask of the events. Each has an `id` and a `title`. The rest is kept as it is, as nothing reads it yet |

**A name is never used for another version,** as what was played on it is counted for it. Give a build with changes that
aren't committed a name of its own. A name is made of `a` to `z`, `0` to `9`, `.`, `-` and `_`.

**Big things are files,** each known by the SHA-256 of what is in it, in small letters. So versions share what they have in
common, and you only send what is new.

### Things

A list of what a player can get to, such as scenes, bosses or items:

```json
[{ "kind": "foe", "name": "heron", "title": "The Heron", "piece": "pond", "x": 9, "y": 2, "group": "garden" }]
```

- **`kind`** is your own word, and **`name`** is what events call it. No two of a kind have the same.
- **`piece`, `x`, `y` and `z`** say where it is. Leave them out if it isn't always in the same place.
- **`was`** is what an earlier version called it.
- **`revision`** starts at 1. Raise it when the thing has changed so much that what happened before shouldn't be added to
  what happens now, such as a boss that has become easier.

### Maps

```json
{ "pieces": [{ "name": "pond", "title": "The Pond", "group": "garden", "x": 30, "y": 0, "width": 20, "height": 8, "level": 0 }] }
```

A piece is a part that stays as it is when the map around it changes, such as a room. `level` is the floor that it is on.
Events say which piece they were in and where in it, so that they go with it when it is moved. A piece can have a `draw`,
for what it looks like. Nothing reads that yet.

`x` counts to the right, `y` upwards, and both in whatever the game measures in, from any corner that it likes.

A game that makes its maps up has none here: see `began` below.

### Events and traits

```json
"events": {
	"fight": {
		"means": 1,
		"fields": { "foe": { "thing": "foe" }, "outcome": ["won", "lost", "left"], "seconds": "time" }
	}
},
"traits": { "slowly": "yes", "played-with": ["keyboard", "controller", "touch"] }
```

| A field is | What it holds |
|---|---|
| `"word"` | Up to 200 letters. Not for what players write, as that can have anything in it |
| `"number"` | |
| `"time"` | Seconds |
| `"yes"` | `true` or `false` |
| `["won", "lost"]` | One of these words |
| `{ "thing": "foe" }` | The name of a thing of that kind |
| `"recording"` | The hash of a file that is sent beside the session |
| `{ "several": … }` | A list of any of the others |

Raise `means` when the same event starts to mean something else, so that the two aren't added up.

## A session

One time that the game was open. It is sent as lines of JSON, a few at a time. The first says what it is:

```json
{"session":"0b6d1f0c9a5e4f7e8d3c2b1a09f8e7d6","copy":"c4a1f2e3d4b5968778695a4b3c2d1e0f","version":"0.2","traits":{"slowly":false}}
```

- **`session`** is made up for each session, and **`copy`** once for each copy of the game. Both are 32 letters and numbers
  from `0` to `9` and `a` to `f`, at random.
- **`ours`** is `true` on the computers that the game is made on, so that you can be told apart from players.

Every other line is an event:

```json
{"event":"fight","time":61.8,"piece":"pond","x":9,"y":2,"foe":"heron","outcome":"won","seconds":17.5}
```

- **`event`** and **`time`** are always there. The time is in seconds since the session began.
- **`piece`, `x`, `y`, `z`** say where it was, **`player`** which player, counted from 1, and **`run`** which run, if it isn't
  the one that began last.
- **The rest are the event's own fields.** One that is left out only hasn't been said.

Five events are there in every game. A version can give the first four more fields.

| | |
|---|---|
| `at` | Somebody was here |
| `reached` | Somebody got to a thing, which `kind` and `thing` name |
| `began` | A **run** began or goes on, which `run` names: one race, one match, one save file. It is 32 letters and numbers as well. A session can have many, and a run can be in many sessions, those of other players included |
| `ended` | It is over. `how` can say how |
| `traits` | Something is so now that wasn't before: `{"event":"traits","time":20,"traits":{"slowly":true}}` |

`began` can have a `map`. It is the name of one that the version has, or says what it was made from:

```json
{"event":"began","time":0,"run":"77aa88bb99cc00dd11ee22ff33445566","map":{"from":{"seed":4711},"generator":2,"fingerprint":"ab12"}}
```

### What is set aside

A session is kept as it comes, even if its version isn't there yet. When it is read, each line is held against the version.
One that doesn't fit isn't counted, and isn't lost either: `GET /games/{game}/sessions/{number}/aside` lists them, each with
a reason.

## Before you record anything

Ask your players first, and say what you record. Make `copy` anew for somebody who has everything deleted, and send no
session of somebody who said no.
