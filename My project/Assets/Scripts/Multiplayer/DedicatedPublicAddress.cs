// Mục đích tệp: địa chỉ công khai mà máy chủ trận chuyên dụng báo cho Photon để máy khách kết nối thẳng, không qua relay.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Đọc PKV_GAME_PUBLIC_HOST ("tên miền", "IP" hoặc "tên:cổng").
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// A dedicated server in a container cannot learn its published UDP endpoint from STUN: the container's outbound
    /// traffic is translated differently from the published port, so the NAT punch fails and Fusion falls back to the
    /// Photon relay. The deployment therefore names the public host and the published port explicitly.
    /// </summary>
    public static class DedicatedPublicAddress
    {
        /// <summary>The environment variable with the public host (domain or IPv4), optionally followed by ":port".</summary>
        public const string Variable = "PKV_GAME_PUBLIC_HOST";

        /// <summary>
        /// Split "host", "host:port" or "a.b.c.d:port". The port defaults to <paramref name="defaultPort"/>, the port the
        /// server binds, which the deployment publishes unchanged. IPv6 literals and empty values are not accepted.
        /// </summary>
        public static bool TryParse(string value, ushort defaultPort, out string host, out ushort port)
        {
            host = null;
            port = defaultPort;
            value = value?.Trim();
            if (string.IsNullOrEmpty(value) || value.Count(c => c == ':') > 1 || value.Any(char.IsWhiteSpace))
                return false;
            int colon = value.IndexOf(':');
            if (colon >= 0)
            {
                if (!ushort.TryParse(value.Substring(colon + 1), out port) || port == 0)
                    return false;
                value = value.Substring(0, colon);
            }
            if (value.Length == 0 || value.Length > 253 || port == 0)
                return false;
            host = value;
            return true;
        }

        /// <summary>Choose the first public-looking IPv4 address of a resolved host.</summary>
        public static IPAddress PickIPv4(IPAddress[] addresses) =>
            addresses?.FirstOrDefault(a => a != null && a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) &&
                !a.Equals(IPAddress.Any));

        /// <summary>
        /// Resolve the configured value to "IPv4" and port. Returns null when nothing is configured or the host does not
        /// resolve, in which case the server keeps Fusion's own address discovery.
        /// </summary>
        public static async Task<(string ip, ushort port)?> ResolveAsync(string value, ushort defaultPort)
        {
            if (!TryParse(value, defaultPort, out string host, out ushort port))
                return null;
            if (IPAddress.TryParse(host, out var literal))
                return literal.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(literal) ? (literal.ToString(), port) : ((string, ushort)?)null;
            try
            {
                var address = PickIPv4(await Dns.GetHostAddressesAsync(host));
                return address == null ? ((string, ushort)?)null : (address.ToString(), port);
            }
            catch (Exception error) when (error is SocketException || error is ArgumentException)
            {
                return null;
            }
        }
    }
}
