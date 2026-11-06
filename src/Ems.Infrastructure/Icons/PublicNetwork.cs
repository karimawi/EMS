using System.Net;
using System.Net.Sockets;

namespace Ems.Infrastructure.Icons;

/// <summary>
/// Keeps the icon finder on the public internet. People type the websites in, so without this someone could enter an
/// internal address and get our server to fetch it for them (server-side request forgery).
/// </summary>
internal static class PublicNetwork
{
    /// <summary>
    /// Opens connections for the icon finder's HTTP handler, but only to public addresses. It runs for every
    /// connection, redirects included, and checks the address we actually connect to, so a DNS answer that changes
    /// between a check and the connection can't slip past.
    /// </summary>
    /// <remarks>
    /// If the server goes out through a proxy, the connection we see here is the one to the proxy. The operator set
    /// that up, so we let it through and leave the destination to the proxy.
    /// </remarks>
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var endpoint = context.DnsEndPoint;
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, cancellationToken);
        var allowed = IsConfiguredProxy(context) ? addresses : Array.FindAll(addresses, IsPublic);
        if (allowed.Length == 0)
        {
            throw new HttpRequestException($"{endpoint.Host} isn't on the public internet, so we won't connect to it.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, endpoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>
    /// True for an address on the public internet. Loopback, the private ranges, link-local (where cloud metadata
    /// services live), carrier-grade NAT, multicast, documentation and the other reserved ranges are all out.
    /// </summary>
    public static bool IsPublic(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicIPv4(address.GetAddressBytes()),
            AddressFamily.InterNetworkV6 => IsPublicIPv6(address.GetAddressBytes()),
            _ => false,
        };
    }

    private static bool IsPublicIPv4(byte[] bytes) => bytes switch
    {
        [0, ..] => false,                       // "this network"
        [10, ..] => false,                      // private
        [100, >= 64 and <= 127, ..] => false,   // carrier-grade NAT
        [127, ..] => false,                     // loopback
        [169, 254, ..] => false,                // link-local
        [172, >= 16 and <= 31, ..] => false,    // private
        [192, 0, 0 or 2, _] => false,           // protocol assignments, documentation
        [192, 88, 99, _] => false,              // old 6to4 relays
        [192, 168, ..] => false,                // private
        [198, 18 or 19, ..] => false,           // benchmarking
        [198, 51, 100, _] => false,             // documentation
        [203, 0, 113, _] => false,              // documentation
        [>= 224, ..] => false,                  // multicast, reserved, broadcast
        _ => true,
    };

    // Only global unicast (2000::/3) is public, minus the documentation range and the two that tunnel into IPv4.
    private static bool IsPublicIPv6(byte[] bytes) => bytes switch
    {
        [0x20, 0x01, 0x0d, 0xb8, ..] => false,  // documentation
        [0x20, 0x01, 0x00, 0x00, ..] => false,  // Teredo
        [0x20, 0x02, ..] => false,              // 6to4
        [var first, ..] => (first & 0xE0) == 0x20,
        _ => false,
    };

    // The handler only ever connects somewhere other than the request's own address when that somewhere is the proxy:
    // a CONNECT request opens a tunnel through it for HTTPS, and plain HTTP gets sent to it as is. The address in a
    // request can come from a form, but where the handler connects can't, so this can't be used to get around the check.
    private static bool IsConfiguredProxy(SocketsHttpConnectionContext context)
    {
        var request = context.InitialRequestMessage;
        if (request.Method == HttpMethod.Connect)
        {
            return true;
        }

        return request.RequestUri is { } destination
            && !(string.Equals(destination.IdnHost, context.DnsEndPoint.Host, StringComparison.OrdinalIgnoreCase)
                && destination.Port == context.DnsEndPoint.Port);
    }
}
