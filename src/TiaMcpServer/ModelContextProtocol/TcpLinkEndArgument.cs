using System.ComponentModel;
using System.Text.Json.Serialization;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>One end of a TCP link as a caller writes it in <c>GenerateTcpLink</c>: unchecked until it becomes a <c>TcpLinkEnd</c>.</summary>
    public sealed class TcpLinkEndArgument
    {
        /// <summary>Creates the argument; System.Text.Json calls this when it reads the caller's object.</summary>
        /// <param name="address">The PLC's IPv4 address.</param>
        /// <param name="port">The PLC's own port.</param>
        /// <param name="connectionId">The ID the PLC's program gives the connection.</param>
        [JsonConstructor]
        public TcpLinkEndArgument(string? address, int port, int connectionId)
        {
            Address = address;
            Port = port;
            ConnectionId = connectionId;
        }

        /// <summary>The PLC's IPv4 address.</summary>
        [Description("The PLC's IPv4 address, e.g. 192.168.0.11")]
        public string? Address { get; }

        /// <summary>The PLC's own port.</summary>
        [Description("The PLC's own port. Active end: 0 lets the CPU choose (usual), or 1 to 49151. Passive end: the port it listens on, 1 to 49151. Ports the CPU keeps (80, 102, 161, 443, 34962-34964) are refused")]
        public int Port { get; }

        /// <summary>The ID the PLC's program gives the connection.</summary>
        [Description("The connection ID in this PLC's program, 1 to 4095, not used by another connection on the same CPU")]
        public int ConnectionId { get; }
    }
}
