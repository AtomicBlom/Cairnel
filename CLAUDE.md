# Cairnel

A server for bug reports and for how games are played. `README.md` says what there is, and `docs/` how to use it.

## Rules

- **Nothing private.** This repository is public. No address, key or name of anybody's computer or game goes into the code,
  the tests, the documentation or a commit message. Examples are about the snail in `docs/example`, at `example.com`.
- **The server knows no game.** What only one game needs is described in that game's version.
- **A version says what exists, and a player's game only what happened.** Nothing that came with a `send` key adds a map, a
  thing or a kind of event.
- **Nothing that runs can be uploaded.** What the server can't do itself is a program of its own beside it, which whoever runs
  the server adds.
- **Strangers will find it.** Every route says what a caller has to be allowed, and one that doesn't is shut. Nobody signs in
  who wasn't invited, and no game is anybody's business who has nothing to do with it. Names of files are made up
  here, or checked. Nothing a player sent is shown as a page: the page puts text in with `html` from `Page/html.js`, and nothing else.
- **Whose word it is is the server's to say.** What a game claims never makes a bug report trusted, and no program's key confirms one.
  Programs report what they find and suggest what to do, and only whoever runs the game decides. So no key has the scopes for both.
- **What is settled changes only by a yes,** and nothing is ever taken out of how it came to that.
- **A release can't be taken back.** Push a `v*` tag only when the owner has said so for that version. `docs/packages.md` says how.
- **What a game sends never breaks.** Players have copies of it that nobody can change any more. If something has to be different, it gets a
  versioned address beside the old one, such as `/v2/games/…`, and the old one goes on as it was. `PromiseTests` holds that, and is only ever added to.
- **The server says which version it is, and the command looks whether they go together.** If an older command would do something wrong now, raise
  `OldestCommand` in the server's `Release.cs`. Commands from before 0.11.0 don't look, so the server has to refuse by itself what they would get wrong.
  `docs/packages.md` says what a version promises.
- **What is kept stays readable.** A change to what is on the disk, or to what a game sends, reads what came before.

## Code

- Comments are short, and say why where the code can't. No history, and no figures that change.
- Tests run the real server over real connections. A new route goes into the table in `DoorTests`.
- `docs/example` is uploaded by the tests as it is.
- A game can't be stopped or slowed down by `BinaryVibrance.Cairnel.Client`: nothing in it waits for the server on the caller's thread, or throws
  because of one. What the player said no to goes nowhere, what is already on its way included.
- The page has no build step and no library. What can be worked out without the browser is in `Page/counting.js`, and is tested with Node.
