# Bringing the command up to date

`dotnet cairnel` says in a line of its own when the server is newer, and which version goes with it. The owner has said yes to that by updating the server, so don't ask again. **Do it before you begin, and never halfway through something.** The older one goes on working until then.

If you were only asked something, and change nothing in the project, leave it. Answer, and mention at the end that there is a newer one.

1. **Look whether somebody has done it already.** Get the newest of the project's main branch. If the `dotnet-tools.json` in there has that version, bring that into your branch, run `dotnet tool restore`, and you are done.
2. **Run the line that it says**, as it stands. Never take a newer version than it names, as one that is newer than the server stops.
3. **Try it**: `dotnet cairnel groups` lists what there is, and says nothing about versions any more.
4. **Commit `dotnet-tools.json` by itself**, and bring it to the main branch in the way that this project has for any change, so that the other computers get it. If that isn't yours to do there, leave it on your branch and say so.
5. **Tell the owner in a line**, with the version that it was and the one that it is, and go on with what you were asked.

**If any of that fails, put `dotnet-tools.json` back as it was**, run `dotnet tool restore`, go on with the older one, and say what went wrong. A server can be newer than what has been released, and then there is nothing to get yet.

This is only for the command. If the project has other packages of Cairnel, they are part of the game or of how it is built: say that there are newer ones, and leave them.
