using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>One PLC at one end of a TCP link: its address, its own port and the ID its program gives the connection.</summary>
    /// <remarks>
    /// The connection ID is the PLC's own: the two ends may use the same number or different ones, and each must not be used
    /// by another connection on its own CPU. Made only through <see cref="Active"/> and <see cref="Passive"/>, so the port
    /// rule that applies to each role cannot be skipped.
    /// </remarks>
    public sealed class TcpLinkEnd
    {
        private TcpLinkEnd(Ipv4Address address, int localPort, PlcConnectionId connectionId)
        {
            Address = address;
            LocalPort = localPort;
            ConnectionId = connectionId;
        }

        /// <summary>The PLC's address.</summary>
        public Ipv4Address Address { get; }

        /// <summary>The PLC's own port; 0 on the active end lets the CPU choose.</summary>
        public int LocalPort { get; }

        /// <summary>The ID the PLC's program gives the connection.</summary>
        public PlcConnectionId ConnectionId { get; }

        /// <summary>The end that establishes the connection: it sends.</summary>
        /// <param name="address">Its address, e.g. <c>192.168.0.11</c>.</param>
        /// <param name="localPort">Its own port: 0 lets the CPU choose one above 49151, which is the usual choice.</param>
        /// <param name="connectionId">The ID its program gives the connection, 1 to 4095.</param>
        /// <returns>The end.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule.</exception>
        public static TcpLinkEnd Active(string? address, int localPort, int connectionId)
        {
            return new TcpLinkEnd(
                RequireHost(address, "activeAddress"),
                CommunicationPorts.RequireActiveLocal(localPort, "activeLocalPort"),
                PlcConnectionId.Create(connectionId, "activeConnectionId"));
        }

        /// <summary>The end that waits for the connection: it receives.</summary>
        /// <param name="address">Its address, e.g. <c>192.168.0.12</c>.</param>
        /// <param name="port">The port it listens on, 1 to 49151.</param>
        /// <param name="connectionId">The ID its program gives the connection, 1 to 4095.</param>
        /// <returns>The end.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule.</exception>
        public static TcpLinkEnd Passive(string? address, int port, int connectionId)
        {
            return new TcpLinkEnd(
                RequireHost(address, "passiveAddress"),
                CommunicationPorts.RequireListening(port, "passivePort"),
                PlcConnectionId.Create(connectionId, "passiveConnectionId"));
        }

        private static Ipv4Address RequireHost(string? text, string what)
        {
            var address = Ipv4Address.Parse(text, what);

            if (!address.IsUnicastHost)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} {address} cannot be a PLC address: 0.0.0.0, loopback (127.x.x.x), multicast and broadcast addresses are refused");
            }

            return address;
        }
    }
}
