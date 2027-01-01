using Microsoft.AspNetCore.Http.Metadata;

namespace BinaryVibrance.Cairnel.Server;

/// <summary>The most that a route takes at once.</summary>
internal sealed record SizeLimit(long? MaxRequestBodySize) : IRequestSizeLimitMetadata
{
	/// <summary>For a route that doesn't say.</summary>
	public const long Usually = 256 << 10;
}
