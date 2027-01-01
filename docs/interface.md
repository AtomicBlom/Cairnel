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
| `GET /` | The page | |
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
| `GET /games/{game}/keys` | Its keys, without the keys themselves | owner, run |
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
| `GET …/sessions`, `GET …/sessions/{number}` | | read, work |
| `GET …/sessions/{number}/aside` | The lines that don't fit its version | read, work |
| `GET …/sessions/{number}/recordings/{hash}` | | read, work |
| `DELETE …/sessions/{number}` | | work |
| `POST …/bugs` | Send a bug report | send |
| `GET …/bugs`, `GET …/bugs/{number}`, `GET …/bugs/{number}/files/{1…}` | | read, work |
| `GET …/bugs/news` | A feed of new ones, as server-sent events | read, work |
| `DELETE …/bugs/{number}` | Its number isn't used again | work |
| `GET …/groups` | | read, work |
| `PUT …/groups/{name}?was={version}` | Write one. `was` is the version that you changed, or 0 for a new one. `409` if somebody else changed it first | work |
| `DELETE …/groups/{name}?was={version}` | | work |

`413` is for something too big, `429` for asking too often, and `507` for a game that has no room left.

## Sending a session

`from` is how many bytes of it were sent before, and the answer is how many the server has now. So a game can lose its
connection at any moment: if the two differ, the answer is `409`, and the game goes on from the number in it. Lines are sent
whole, at most 256 KB at a time.

## Sending a bug report

A form (`multipart/form-data`) of at most 80 MB. Its first part is called `bug` and is JSON:

```json
{ "id": "5d0e…", "version": "0.2", "made": "2027-01-01T12:00:00Z", "text": "The heron is stuck", "session": "0b6d…", "about": { "Where": "The Pond" } }
```

`id` is 32 letters and numbers that the game makes up, so that a report sent twice is one. `session`, `about` and `isCrash`
can be left out. Up to eight files can follow, each in a part called `file`. The answer is the report's number: `201` if it is
new, and `200` if it was there.

## The feed

`GET …/bugs/news` says `listening` at once and then every 20 seconds, and `bug` with the number of each new one. Look at
`GET …/bugs` after the first `listening`, and you miss none.
