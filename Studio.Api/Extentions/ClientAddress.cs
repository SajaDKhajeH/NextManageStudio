using System.Net;
using System.Net.Sockets;

namespace Studio.Api.Extensions;

/// <summary>Rate-limit partition of the connection address — never of anything the caller can write in the request.</summary>
public static class ClientAddress
{
    public static string PartitionKey(HttpContext httpContext) => PartitionKey(httpContext.Connection.RemoteIpAddress);

    /// <summary>One IPv6 customer owns a whole /64, so its addresses share one budget; IPv4 counts per address.</summary>
    public static string PartitionKey(IPAddress? address)
    {
        if (address is null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8)) + "/64"
            : address.ToString();
    }
}
