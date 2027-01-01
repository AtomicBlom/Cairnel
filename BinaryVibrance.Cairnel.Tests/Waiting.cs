namespace BinaryVibrance.Cairnel.Tests;

internal static class Waiting
{
	/// <summary>Wait until something is so, and fail if it takes too long.</summary>
	public static async Task Until(Func<Task<bool>> isSo)
	{
		using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(30));
		while (!await isSo())
			await Task.Delay(20, patience.Token);
	}

	public static Task Until(Func<bool> isSo) => Until(() => Task.FromResult(isSo()));

	/// <summary>Give something that isn't to happen the time to.</summary>
	public static Task Awhile() => Task.Delay(300);
}
