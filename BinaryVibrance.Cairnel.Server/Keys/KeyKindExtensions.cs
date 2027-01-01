namespace BinaryVibrance.Cairnel.Server.Keys;

internal static class KeyKindExtensions
{
	extension(KeyKind kind)
	{
		public May May => kind switch
		{
			KeyKind.Send => May.Send,
			KeyKind.Version => May.Describe,
			KeyKind.Read => May.Read,
			KeyKind.Work => May.Read | May.Work,
			_ => May.Nothing,
		};
	}
}
