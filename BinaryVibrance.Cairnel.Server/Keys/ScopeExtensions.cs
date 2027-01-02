namespace BinaryVibrance.Cairnel.Server.Keys;

internal static class ScopeExtensions
{
	// A program that could do these as well would say yes to what it suggested itself, or vouch for what it found
	private static readonly Scope[] NeverWithTrusted = [Scope.Report, Scope.Sort, Scope.Suggest, Scope.Group, Scope.Delete];

	extension(Scope scope)
	{
		public May May => scope switch
		{
			Scope.Send => May.Send,
			Scope.Trusted => May.Send | May.Vouch,
			Scope.Version => May.Describe,
			Scope.Read => May.Read,
			Scope.Report => May.Report,
			Scope.Sort => May.Sort,
			Scope.Suggest => May.Suggest,
			Scope.Group => May.Group,
			Scope.Delete => May.Delete,
			_ => May.Nothing,
		};
	}

	extension(IReadOnlyList<Scope> scopes)
	{
		public May May => scopes.Aggregate(May.Nothing, static (all, scope) => all | scope.May);

		/// <summary>Why no key can have just these, or null if one can.</summary>
		public string? Objection => scopes.Count == 0 ? "A key has to have at least one scope."
			: scopes.Distinct().Count() > 1 && scopes.Contains(Scope.Send) ? "A key with send goes out in the game, where anybody can find it, so it has nothing else."
			: scopes.Contains(Scope.Trusted) && scopes.Any(NeverWithTrusted.Contains) ? "A key with trusted decides for whoever runs the game, so it can't report, sort, suggest, group or delete as well. Make two."
			: null;
	}
}
