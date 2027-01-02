# The packages

| | |
|---|---|
| [BinaryVibrance.Cairnel.Client](../BinaryVibrance.Cairnel.Client) | For a game: sends sessions and bug reports |
| [BinaryVibrance.Cairnel.Command](../BinaryVibrance.Cairnel.Command) | The command `cairnel`, for whoever works on a game: sorting and fixing bug reports, what there is to settle, and a copy of what is settled |
| [BinaryVibrance.Cairnel.Tools](../BinaryVibrance.Cairnel.Tools) | For a deploy and a game's tests: describes, checks and uploads a version |
| [BinaryVibrance.Cairnel.Server](../BinaryVibrance.Cairnel.Server) | For a game's tests: the server itself, in their own process |
| [BinaryVibrance.Cairnel.Format](../BinaryVibrance.Cairnel.Format) | What the tools and the server share |

They are on nuget.org:

```sh
dotnet add package BinaryVibrance.Cairnel.Client
```

A game needn't be written in .NET. [The HTTP interface](interface.md) is all that the packages use.

## Before a release

Each push to `main` has a test build on GitHub Packages, such as `0.5.0-ci.12`. GitHub gives them only to somebody who has
[a token](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry), even
though anybody may read the code.

To try a change of your own, make the packages from your checkout, into a folder, with a version that there is nowhere else. NuGet
keeps what it has once had of a version, and never looks again:

```sh
dotnet pack BinaryVibrance.Cairnel.slnx -c Release -o ~/packages -p:Version=0.5.0-mine.1
```

Then say where that is in the `nuget.config` beside the game's solution:

```xml
<configuration>
	<packageSources>
		<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
		<add key="cairnel" value="/home/you/packages" />
	</packageSources>
	<packageSourceMapping>
		<packageSource key="nuget.org"><package pattern="*" /></packageSource>
		<packageSource key="cairnel"><package pattern="BinaryVibrance.Cairnel.*" /></packageSource>
	</packageSourceMapping>
</configuration>
```

## What a version promises

All packages and the server have the same version, and it goes by [semantic versioning](https://semver.org). Until 1.0 the number in the middle counts for more:

| | Until 1.0 | From then on |
|---|---|---|
| Only puts something right | 0.11.**1** | 1.0.**1** |
| Adds something, and what was there goes on as it was | 0.**12**.0 | 1.**1**.0 |
| Breaks something for an older command, which is refused from then on, or for a program of somebody's own | 0.**12**.0 | **2**.0.0 |
| Breaks something for a game | Never | Never |

**The command looks whether it goes together with the server** before it changes anything there:

| The command is | |
|---|---|
| newer, by more than the last number | It stops, as the server doesn't know all that it asks for. Bring the server up to date, or go back to the command that goes with it, which it says how to do |
| older | It goes on, and says that there is a newer one |
| older than the oldest that the server takes | It stops, and says how to bring it up to date |

So **update the server first**, and the command in the game's repository after that. Nobody has to hurry with the second.

Commands from before 0.11.0 don't look. They only say that the server has nothing like what they asked for.

## Releasing

`Version` in `Directory.Build.props` is the next release. Once `main` has it, and has passed, tag it:

```sh
git tag v0.5.0
git push origin v0.5.0
```

After the tests, that publishes it to nuget.org, for good: a version there can be hidden, but not taken back or replaced. A tag that
isn't `Version` publishes nothing. Raise `Version` right after a release, or the next test builds count as older than it.

nuget.org has to know the repository. Whoever owns the packages there adds a policy for trusted publishing that names `ci.yml`, and
the repository has their name on nuget.org as the secret `NUGET_USER`.
