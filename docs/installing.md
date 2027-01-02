# Installing Cairnel

It needs a computer that is always on, and an address with HTTPS if games are to reach it from elsewhere. A Raspberry Pi
with a 64-bit system is enough.

## 1. Make the image

On any computer with the [.NET 11 SDK](https://dotnet.microsoft.com/download). It needn't be the one that Cairnel will run
on, and it needs no Docker.

```sh
dotnet publish BinaryVibrance.Cairnel.Server -c Release -r linux-arm64 \
    -t:PublishContainer -p:ContainerArchiveOutputPath=../cairnel.tar
```

`linux-arm64` is for a Raspberry Pi and other ARM computers. Use `linux-x64` for most others.

That puts `cairnel.tar` here. Copy it to the computer that it will run on, and load it there:

```sh
docker load -i cairnel.tar
```

## 2. Start it

Make a folder for its data. Nobody else needs to read it, as the owner's key is in there.

```sh
mkdir -p ~/cairnel && chmod 700 ~/cairnel
```

Save this as `compose.yml`, and start it with `docker compose up -d`:

```yaml
services:
  cairnel:
    image: cairnel:latest
    pull_policy: never
    container_name: cairnel
    restart: unless-stopped
    user: "1000:1000"          # who owns the folder: id -u and id -g say
    cap_drop: [ALL]
    security_opt: ["no-new-privileges:true"]
    ports:
      - "127.0.0.1:5080:5080"  # only for the web server on the same computer
    volumes:
      - ~/cairnel:/data
```

`curl http://localhost:5080/status` answers `ok`.

## 3. Put a web server in front of it

Cairnel speaks plain HTTP, so that something else can look after HTTPS. With [Caddy](https://caddyserver.com) that is all
there is to it:

```caddy
cairnel.example.com {
	reverse_proxy localhost:5080
}
```

With another one, such as nginx:

- **Let through 80 MB** at once, as a bug report can have a picture of a big screen in it.
- **Don't hold answers back** (`proxy_buffering off`), as the feed of new bug reports never ends.
- **Pass on that it came over HTTPS** in `X-Forwarded-Proto`, and the name in `Host` as it was. GitHub sends people back
  to the address that Cairnel takes from those two.
- **Pass on the caller's address** in `X-Forwarded-For`. Cairnel only counts by it how much each caller asks, and never
  writes it down. If you tell your players that no addresses are kept, turn off the access log here too.

Don't let it be reached over plain HTTP from elsewhere. Every request has a key in it.

## 4. Register a game and make its keys

The owner's key was made when it first started. On the computer that it runs on:

```sh
OWNER=$(cat ~/cairnel/owner-key)
AT=http://localhost:5080

curl -X PUT $AT/games/snail-post -H "Authorization: Bearer $OWNER" \
    --json '{ "title": "Snail Post" }'

curl $AT/games/snail-post/keys -H "Authorization: Bearer $OWNER" \
    --json '{ "scopes": ["send"], "note": "in the game" }'
```

The second answers with a key. **It is only ever shown once:** the server keeps a hash of it.

### Scopes

A key does what its scopes say, and nothing else. Give each program those that it needs:

| Scope | For | Where to keep it |
|---|---|---|
| `send` | Sending sessions and bug reports, and deleting what one copy of the game sent | In the game. Anybody can find it there, so it opens nothing else, and what comes with it is a stranger's word |
| `trusted` | The same, and what comes with it is taken for yours. It also [answers what programs suggest](interface.md#deciding) | On your own computers. **Never in a copy that you give away** |
| `version` | Uploading versions | Where you build releases |
| `read` | Reading everything of the game | With you |
| `report` | Reporting [what a program found](interface.md#what-a-program-found) as it worked on the game | With whoever fixes bugs, as are all of these |
| `sort` | Saying what bug reports are about, what came of trying and fixing them, and closing them | |
| `suggest` | Suggesting what to do about them, talking about it, asking [questions](interface.md#questions), and writing [plans](interface.md#plans) | |
| `group` | Writing the groups that they are fixed in, taking one, and writing in [the log](interface.md#the-log) | |
| `delete` | Deleting sessions, and bug reports that are confirmed | |

A program that sorts and fixes bug reports needs `read`, `report`, `sort`, `suggest` and `group`. Two scopes don't go with others:

- **`send` is by itself,** as anybody can take it out of the game.
- **`trusted` goes with `read` and `version` only.** A program that has it decides for you, and mustn't be the one that suggests or reports as well.

A key can also be made with a `kind`: `send`, `trusted`, `version`, `read`, or `work`, which is `read`, `sort`, `suggest`, `group` and `delete`. Keys from
before there were scopes are of a kind, and do what they always did. To have one do more, make another and delete the old one.

Make a new `send` key for a new release whenever you like. The old one goes on working for everybody who hasn't updated,
until you delete it.

### Whose word a bug report is

Anybody can take the `send` key out of your game and send whatever they like with it. That matters most if a program reads your
bug reports and acts on them, as what a stranger writes may be meant to talk it into something. So the server writes down which key
each one came with, and its JSON has `isVouchedFor`:

- **With a `trusted` key,** it is your own. A program may act on it.
- **With a `send` key,** it isn't, until somebody who runs the game has confirmed it on the page. Until then a program should only
  try what it describes, and [attach what it found](interface.md#evidence). No program's key can confirm or delete it.
- **With a `report` key,** a program of yours found it. That waits for you in the same way, as what strangers write may have talked it into that.

## 5. Let people in

Programs have keys, and people sign in with GitHub. Without this step nobody can, and everything else works all the same.

**Tell GitHub about your server,** once. Make an [OAuth app](https://github.com/settings/applications/new) there:

| | |
|---|---|
| Application name | Anything, such as `Cairnel`. People see it when they sign in |
| Homepage URL | `https://cairnel.example.com` |
| Authorization callback URL | `https://cairnel.example.com/sign-in/back` |

GitHub then shows a client ID, and makes a client secret. Save both in the data folder as `github.json`, where nobody else
can read it, and start Cairnel again:

```sh
(umask 077 && cat > ~/cairnel/github.json) <<'END'
{ "id": "the client ID", "secret": "the client secret" }
END
docker compose restart
```

**Invite yourself,** by your name on GitHub. With `isOwner` you may do all that the owner's key does:

```sh
curl $AT/people -H "Authorization: Bearer $OWNER" --json '{ "name": "octocat", "isOwner": true }'
```

Then open your server in a browser. Cairnel asks GitHub for nothing but who somebody is, and keeps their name and number.

**Others** come in by invitation only, and by their number at GitHub, so nobody gets in by taking a name that somebody gave up.

| Invite them | And they |
|---|---|
| To a game, to `look` | See everything of that game |
| To a game, to `sort` | Also deal with its bug reports and sessions |
| To a game, to `run` it | Also confirm what players report, decide what becomes of bug reports, make its keys, upload its versions and invite others to it |
| To the server, with `addsGames` | May register games of their own, at most ten, and run those |
| To the server, with `isOwner` | Have the server as you do |

```sh
curl $AT/games/snail-post/people -H "Authorization: Bearer $OWNER" --json '{ "name": "octocat", "role": "look" }'
```

Whoever has the server sees which games there are, and can give each more room. They don't see into one that somebody else
runs, unless they are invited to it. That is a courtesy, though, and not a lock: it is all on your disk, and your friends
should know that.

Somebody whom you remove is out at once, and the keys that they made stop working, but for `send` keys, as those are in copies of
the game. The same goes for the keys of somebody who no longer has the server, in the games that they don't run. They stay signed in for 30 days otherwise, and for longer if they keep coming back.

All of this is on the page too, once you are in: who is invited to a game and its keys are under **People and keys**, and who may sign
in is in the menu with your name.

## How much it keeps

Each game has room for 2048 MB of bug reports, 512 MB of sessions, 1024 MB of recordings, 512 MB of files for its
versions and 256 MB of pictures in what is written about it. Once it is full it takes no more, and what is there stays. Only the bug reports that are closed make way, and they go by themselves
after 30 days. So do pictures that nothing has shown for 30 days, once there is no room for another. What comes with a `send` key only ever fills three quarters
of it, and there can be 1000 bug reports at a time that nobody has confirmed, so that a stranger who sends a lot on purpose doesn't
keep you from sending yours. What programs found fills a quarter of it at most until you confirm it. To change how much room there is, say so when you register it, which you
can do again at any time:

```json
{ "title": "Snail Post", "room": { "bugs": 4096, "sessions": 1024, "recordings": 0, "files": 512, "pictures": 256 } }
```

Leave `room` out, and it stays as it is.

## Links to the files of a game

Programs often name a file of the game in what they write. To have those be links, say where its repository can be read, with `{path}` for the file:

```json
{ "title": "Snail Post", "files": "https://example.com/snail-post/blob/main/{path}" }
```

`""` takes that away again. Whoever runs the game can also do it on the page, under *People and keys*.

## Backing it up, and moving it

Everything is in its one folder, which holds secrets, so keep a copy of it as safe as the folder. Stop it, copy the
folder, and start it again. The same goes for an update: make the new image, load it, and run `docker compose up -d`.
