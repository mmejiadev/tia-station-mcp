using System.Globalization;
using System.Text;

namespace TiaMcpServer.Communications
{
    /// <summary>Writes the SCL that fills a <c>TCON_IP_v4</c>, the description of a connection the program sets up itself.</summary>
    /// <remarks>
    /// The values are the ones measured working on 2026-12-04 between two PLCSIM Advanced controllers: interface 64, TCP as
    /// connection type 16#0B, the active end naming its partner's address and port. Every value written comes from a type
    /// that has already checked it - an address, a port, a connection ID - so nothing a caller typed reaches the source as
    /// text.
    /// </remarks>
    internal static class TconIpV4Scl
    {
        /// <summary>
        /// The hardware identifier of the CPU's first PROFINET interface (X1) on S7-1200 and S7-1500 CPUs. A second
        /// interface or a communication processor has another one, which TIA Portal shows in the interface's properties.
        /// </summary>
        internal const int FirstInterfaceId = 64;

        /// <summary>TCP, as <c>TCON_IP_v4.ConnectionType</c> names it.</summary>
        internal const string TcpConnectionType = "16#0B";

        private const char Indent = '\t';
        private const int Octets = 4;

        /// <summary>Writes the assignments for one end of a link, seen from that end.</summary>
        /// <param name="variable">The <c>TCON_IP_v4</c> to fill, e.g. <c>#conn</c>.</param>
        /// <param name="local">This PLC's end.</param>
        /// <param name="remote">The partner's end.</param>
        /// <param name="isActive">Whether this end establishes the connection.</param>
        /// <returns>One assignment per line.</returns>
        internal static string WriteAssignments(string variable, TcpLinkEnd local, TcpLinkEnd remote, bool isActive)
        {
            var text = new StringBuilder();
            AppendLine(text, variable, "InterfaceId", FirstInterfaceId.ToString(CultureInfo.InvariantCulture));
            AppendLine(text, variable, "ID", local.ConnectionId.SclLiteral);
            AppendLine(text, variable, "ConnectionType", TcpConnectionType);
            AppendLine(text, variable, "ActiveEstablished", isActive ? "TRUE" : "FALSE");

            for (var position = 1; position <= Octets; position++)
            {
                AppendLine(text, variable, $"RemoteAddress.ADDR[{position}]", remote.Address.GetOctet(position).ToString(CultureInfo.InvariantCulture));
            }

            AppendLine(text, variable, "RemotePort", remote.LocalPort.ToString(CultureInfo.InvariantCulture));
            AppendLine(text, variable, "LocalPort", local.LocalPort.ToString(CultureInfo.InvariantCulture));

            return text.ToString();
        }

        private static void AppendLine(StringBuilder text, string variable, string member, string value)
        {
            text.Append(Indent).Append(variable).Append('.').Append(member).Append(" := ").Append(value).Append(";\n");
        }
    }
}
