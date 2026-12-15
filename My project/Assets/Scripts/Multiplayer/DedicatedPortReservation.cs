// Mục đích tệp: mỗi tiến trình máy chủ trận giữ riêng một cổng UDP trong dải cho phép.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các replica chạy chung mạng host và
// không được trùng cổng; cổng được giữ suốt vòng đời tiến trình để Fusion dùng lại cho từng trận.
using System;
using System.Net;
using System.Net.Sockets;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// Several dedicated workers share the host's network so each can announce the UDP port it really listens on.
    /// A worker claims the first free port of the range by holding a TCP listener on the same number for its whole
    /// life (TCP and UDP ports are separate, so Fusion can still bind the UDP port); the TCP bind is atomic, so two
    /// workers starting together cannot pick the same port.
    /// </summary>
    public sealed class DedicatedPortReservation : IDisposable
    {
        /// <summary>The environment variable with the UDP range, for example "3669-4168".</summary>
        public const string RangeVariable = "PKV_GAME_UDP_RANGE";
        readonly TcpListener claim;

        /// <summary>The UDP port this worker owns.</summary>
        public ushort Port { get; }

        DedicatedPortReservation(TcpListener claim, ushort port) { this.claim = claim; Port = port; }

        /// <summary>Parse "first-last" or a single port. Ports must be between 1 and 65535, first ≤ last.</summary>
        public static bool TryParseRange(string value, out ushort first, out ushort last)
        {
            first = last = 0;
            value = value?.Trim();
            if (string.IsNullOrEmpty(value))
                return false;
            int dash = value.IndexOf('-');
            string a = dash < 0 ? value : value.Substring(0, dash), b = dash < 0 ? value : value.Substring(dash + 1);
            return ushort.TryParse(a.Trim(), out first) && ushort.TryParse(b.Trim(), out last) && first > 0 && first <= last;
        }

        /// <summary>
        /// Claim the first port of [first, last] that is free for both the TCP claim and UDP. Returns null when every
        /// port is taken.
        /// </summary>
        public static DedicatedPortReservation Claim(ushort first, ushort last, IPAddress bind = null)
        {
            bind ??= IPAddress.Any;
            for (int port = first; port <= last; port++)
            {
                TcpListener listener = null;
                try
                {
                    listener = new TcpListener(bind, port);
                    // Linux never lets two sockets listen on one TCP port without SO_REUSEPORT; Windows needs this flag.
                    if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                        listener.ExclusiveAddressUse = true;
                    listener.Start(1);
                    // Fusion binds the UDP port per match: best effort check that nothing else holds it now. Without
                    // SO_REUSEADDR the bind fails on a held port (a holder that set it may still go unnoticed on Linux;
                    // the TCP claim above is what keeps workers apart).
                    using (var probe = new Socket(bind.AddressFamily, SocketType.Dgram, ProtocolType.Udp))
                    {
                        probe.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, false);
                        probe.Bind(new IPEndPoint(bind, port));
                    }
                    return new DedicatedPortReservation(listener, (ushort)port);
                }
                catch (SocketException)
                {
                    listener?.Stop();
                }
            }
            return null;
        }

        /// <summary>Release the claim.</summary>
        public void Dispose() => claim.Stop();
    }
}
