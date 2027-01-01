# The packages

| | |
|---|---|
| [BinaryVibrance.Cairnel.Client](../BinaryVibrance.Cairnel.Client) | For a game: sends sessions and bug reports |
| [BinaryVibrance.Cairnel.Tools](../BinaryVibrance.Cairnel.Tools) | For a deploy and a game's tests: describes, checks and uploads a version |
| [BinaryVibrance.Cairnel.Format](../BinaryVibrance.Cairnel.Format) | What the other one and the server share |

They aren't on nuget.org. Make them from a checkout, into a folder of your own:

```sh
dotnet pack BinaryVibrance.Cairnel.slnx -c Release -o ~/packages
```

A folder is all that NuGet needs. Say where it is in the `nuget.config` beside the game's solution:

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

```sh
dotnet add package BinaryVibrance.Cairnel.Client
```

**Raise the version for every change:** NuGet keeps what it has once had of a version, and never looks again. That is `Version` in
`Directory.Build.props`, or `-p:Version=0.1.1` as you pack.

A game needn't be written in .NET. [The HTTP interface](interface.md) is all that the packages use.
