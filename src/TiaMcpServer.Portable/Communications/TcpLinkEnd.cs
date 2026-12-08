using System;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>One PLC at one end of a TCP link: its address, its own port and the ID its program gives the connection.</summary>
    /// <remarks>
    /// The connection ID is the PLC's own: the two ends may use the same number or different ones, and each must not be used
    /// by another connection on its own CPU. Made only through the <c>Active</c> and <c>Passive</c> factories, so the port rule that applies to each role cannot be
    /// skipped.
    /// </remarks>
    public sealed class TcpLinkEnd
    {
        private const string ActiveRole = "active";
        private const string PassiveRole = "passive";
        private const string AddressField = ".address";
        private const string PortField = ".port";
        private const string ConnectionIdField = ".connectionId";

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
            return Active(address, localPort, connectionId, ActiveRole);
        }

        /// <summary>The end that establishes the connection, named for its role in the refusals, e.g. <c>client</c>.</summary>
        /// <param name="address">Its address, e.g. <c>192.168.0.11</c>.</param>
        /// <param name="localPort">Its own port: 0 lets the CPU choose one above 49151, which is the usual choice.</param>
        /// <param name="connectionId">The ID its program gives the connection, 1 to 4095.</param>
        /// <param name="role">What the end is called, e.g. <c>client</c>: a refusal names <c>client.address</c>, as the tool's JSON does.</param>
        /// <returns>The end.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule.</exception>
        /// <exception cref="ArgumentException">When <paramref name="role"/> is empty: a refusal would name no field.</exception>
        public static TcpLinkEnd Active(string? address, int localPort, int connectionId, string role)
        {
            RequireRole(role);

            return new TcpLinkEnd(
                RequireHost(address, role + AddressField),
                CommunicationPorts.RequireActiveLocal(localPort, role + PortField),
                PlcConnectionId.Create(connectionId, role + ConnectionIdField));
        }

        /// <summary>The end that waits for the connection: it receives.</summary>
        /// <param name="address">Its address, e.g. <c>192.168.0.12</c>.</param>
        /// <param name="port">The port it listens on, 1 to 49151.</param>
        /// <param name="connectionId">The ID its program gives the connection, 1 to 4095.</param>
        /// <returns>The end.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule.</exception>
        public static TcpLinkEnd Passive(string? address, int port, int connectionId)
        {
            return Passive(address, port, connectionId, PassiveRole);
        }

        /// <summary>The end that waits for the connection, named for its role in the refusals, e.g. <c>server</c>.</summary>
        /// <param name="address">Its address, e.g. <c>192.168.0.12</c>.</param>
        /// <param name="port">The port it listens on, 1 to 49151.</param>
        /// <param name="connectionId">The ID its program gives the connection, 1 to 4095.</param>
        /// <param name="role">What the end is called, e.g. <c>server</c>: a refusal names <c>server.port</c>, as the tool's JSON does.</param>
        /// <returns>The end.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule.</exception>
        /// <exception cref="ArgumentException">When <paramref name="role"/> is empty: a refusal would name no field.</exception>
        public static TcpLinkEnd Passive(string? address, int port, int connectionId, string role)
        {
            RequireRole(role);

            return new TcpLinkEnd(
                RequireHost(address, role + AddressField),
                CommunicationPorts.RequireListening(port, role + PortField),
                PlcConnectionId.Create(connectionId, role + ConnectionIdField));
        }

        private static void RequireRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException("A link end needs the role its refusals name, e.g. client", nameof(role));
            }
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
