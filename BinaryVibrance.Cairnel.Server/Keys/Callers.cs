using System.Net;
using System.Net.Sockets;

namespace BinaryVibrance.Cairnel.Server.Keys;

/// <summary>Tells callers apart, to count by. It is only ever held in memory.</summary>
internal static class Callers
{
	/// <summary>Where a caller is. Behind a proxy that is the last address it adds, as the rest is whatever the caller said.</summary>
	public static string AddressOf(HttpContext context)
	{
		var from = Plain(context.Connection.RemoteIpAddress ?? IPAddress.None);
		// Only something on a private network is taken for a proxy
		if (IsPrivate(from) && IPAddress.TryParse(context.Request.Headers["X-Forwarded-For"].LastOrDefault()?.Split(',')[^1].Trim(), out var forwarded))
			from = Plain(forwarded);
		return from.AddressFamily == AddressFamily.InterNetworkV6 ? NetworkOf(from) : from.ToString();
	}

	/// <summary>Have the server know that it is asked over HTTPS, where a proxy sees to that, as GitHub sends people back to where it says that it is.</summary>
	public static void SetScheme(HttpContext context)
	{
		if (IsPrivate(Plain(context.Connection.RemoteIpAddress ?? IPAddress.None)) && context.Request.Headers["X-Forwarded-Proto"] == "https")
			context.Request.Scheme = "https";
	}

	private static IPAddress Plain(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

	private static bool IsPrivate(IPAddress address) => IPAddress.IsLoopback(address) || address.IsIPv6UniqueLocal
		|| address.GetAddressBytes() is [10, _, _, _] or [172, >= 16 and < 32, _, _] or [192, 168, _, _];

	// One home has more addresses than could be counted, and they all begin the same
	private static string NetworkOf(IPAddress address) => Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8));
}
