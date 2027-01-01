using System.Net.Http.Json;
using BinaryVibrance.Cairnel.Client;
using BinaryVibrance.Cairnel.Client.Storage;
using BinaryVibrance.Cairnel.Server.Sessions;

namespace BinaryVibrance.Cairnel.Tests;

/// <summary>A game that is open, in a folder of its own on this computer.</summary>
internal static class Playing
{
	private static readonly CairnelOptions Quick = new() { Keep = TimeSpan.FromMilliseconds(20), Send = TimeSpan.FromMilliseconds(20) };

	extension(Running running)
	{
		/// <summary>Where the game keeps what it hasn't sent.</summary>
		public string Unsent => running.Inside("the-game");

		public CairnelClient Play(CairnelOptions? options = null) => running.PlayAt(running.Address, options);

		public CairnelClient PlayAt(Uri address, CairnelOptions? options = null) => new(new GameServer(address, "snail", running.Key("send")), new FolderStorage(running.Unsent), "0.2", options ?? Quick);

		/// <summary>The files that the game has still to send.</summary>
		public string[] Left() => Directory.Exists(running.Unsent) ? [.. Directory.EnumerateFiles(running.Unsent).Select(static path => Path.GetFileName(path)).Where(static name => name != "consent.json")] : [];

		public async Task<ListedSession[]> Sessions()
		{
			using var reader = running.Caller("read");
			return (await reader.GetFromJsonAsync<ListedSession[]>("sessions"))!;
		}

		public async Task<string[]> Lines(string session)
		{
			if ((await running.Sessions()).FirstOrDefault(kept => kept.Session == session) is not { } there)
				return [];
			using var reader = running.Caller("read");
			return (await reader.GetStringAsync($"sessions/{there.Number}")).Split('\n', StringSplitOptions.RemoveEmptyEntries);
		}
	}
}
