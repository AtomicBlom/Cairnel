# Reports

A version says what to ask of what was played, under `reports`. The page shows each one, and opens with a sentence for
whatever stands out. Nothing else has to be set up, and [the example](example/version.json) has one of each kind.

Each has an `id`, which is what the page calls it in an address, and a `title`. A `note` goes below that. Uploading a
version with a report that could only ever be empty fails, and says why.

## Tables and bars

```json
{
	"id": "foes", "title": "Foes", "show": "table", "of": "fight", "by": ["foe"], "head": "Foe", "sort": "Tries",
	"columns": [
		{ "title": "Players", "count": "players" },
		{ "title": "Tries", "count": "events" },
		{ "title": "Won", "share": "events", "where": { "outcome": "won" } },
		{ "title": "Time to win", "middle": "seconds", "where": { "outcome": "won" } }
	]
}
```

| | |
|---|---|
| `show` | `table`, or `bars`, which are as long as the first column and have the others below |
| `of` | The event, or `*` for every one of them |
| `by` | What makes a row: fields of the event, or what goes for any event |
| `columns` | See below |
| `split` | A field whose values are counted within each row |
| `last` | Only the last event of each of these, such as `["player"]` for the last of each player |
| `where` | Only events that are like this |
| `sort` | The column that the rows go by, the most first |
| `only` | A column that a row has to have something in |
| `head` | What to put over the names of the rows |

`piece`, `group`, `player`, `session`, `run`, `x`, `y`, `z` and every trait go for any event.

A column is exactly one of these:

- **`count`**: how many `events`, `players` or `sessions`.
- **`share`**: the same, as a share of all of those in the row.
- **`middle`, `mean`, `sum`, `least` or `most`** of a field. Half are more than the middle one, and half are less.

`where` has a value for each field, `{ "over": 45 }` or `{ "under": 45 }`. A list of several is any of them.

## How far players get

```json
{
	"id": "far", "title": "How far players get", "show": "funnel",
	"steps": [
		{ "title": "Found a letter", "any": { "kind": "letter" } },
		{ "title": "Met {title}", "each": { "kind": "foe" } }
	]
}
```

`any` is one step, for getting to any thing that is like this, and `each` is a step for each of them. What a thing is like
goes by its `kind`, `group` and `name`. The steps that most players got to come first.

## What nobody got to

```json
{ "id": "missed", "title": "What nobody has got to", "show": "missed" }
```

What most players walked past comes first. Somebody walked past a thing if they were in its piece, in a version that had it.

## What stands out

A report can have a `notice`, which the page says first once there is something to say:

```json
"notice": { "say": "Players won {Won} of their fights with {row}, in {Tries} tries.", "by": "Won", "least": true, "from": { "Players": 3 } }
```

| | |
|---|---|
| `say` | The sentence. What is in brackets is a column, `{row}` for what the row is called, or `{split}` for what there is most of in it |
| `by` | The column whose most stands out, or whose least with `least` |
| `of` | A column that it is a share of |
| `from` | How much there has to be in some columns before anything is said |

A funnel says between which two steps most players stop, with `{before}`, `{had}`, `{after}` and `{have}`, and `from` has
`players`. What nobody got to has `{title}`, `{piece}` and `{passed}`. `from` has `passed`, and `kinds` says which kinds of
thing are worth saying.

## What is counted

- **Versions are counted together.** Each session is held against its own version, and then against the one that you look
  at. What the newer one doesn't have, or has with another `revision` or `means`, isn't counted.
- **Sessions are left out** if their traits are like `leaveOut` in the version, such as `{ "slowly": true }`.
- **"Us" are the sessions that were sent with a `trusted` key** and say that they are `ours`. Everybody else is a player.
