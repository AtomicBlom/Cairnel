namespace BinaryVibrance.Cairnel.Server.Keys;

internal static class KeyKindExtensions
{
	extension(KeyKind kind)
	{
		/// <summary>What a key of this kind has always been able to do. One that is out there already never gets any more than that.</summary>
		public IReadOnlyList<Scope> Scopes => kind switch
		{
			KeyKind.Send => [Scope.Send],
			KeyKind.Trusted => [Scope.Trusted],
			KeyKind.Version => [Scope.Version],
			KeyKind.Read => [Scope.Read],
			KeyKind.Work => [Scope.Read, Scope.Sort, Scope.Suggest, Scope.Group, Scope.Delete],
			_ => [],
		};
	}
}
