using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>A Modbus TCP link between two PLCs, described once: MB_CLIENT on one, MB_SERVER on the other.</summary>
    /// <remarks>
    /// As with <see cref="TcpLinkSpecification"/>, both ends come from one description, so each names the other's real
    /// address and port. The server is told the client's address as well: the V21 help on MB_SERVER says a specific address
    /// makes the server respond only to requests from it, where 0.0.0.0 would answer anyone who reaches the port.
    /// </remarks>
    public sealed class ModbusLinkSpecification
    {
        /// <summary>The client's role, as the tool's JSON names it and refusals quote it: <c>client.port</c>.</summary>
        public const string ClientRole = "client";

        /// <summary>The server's role, as the tool's JSON names it and refusals quote it: <c>server.port</c>.</summary>
        public const string ServerRole = "server";

        private ModbusLinkSpecification(CommunicationName name, TcpLinkEnd client, TcpLinkEnd server, ModbusRegisters registers)
        {
            Name = name;
            Client = client;
            Server = server;
            Registers = registers;
        }

        /// <summary>The name the blocks are built from.</summary>
        public CommunicationName Name { get; }

        /// <summary>The PLC that connects and sends requests.</summary>
        public TcpLinkEnd Client { get; }

        /// <summary>The PLC that listens and holds the registers.</summary>
        public TcpLinkEnd Server { get; }

        /// <summary>The registers each request moves.</summary>
        public ModbusRegisters Registers { get; }

        /// <summary>Describes a link.</summary>
        /// <param name="name">The name the blocks are built from, e.g. <c>Press</c>.</param>
        /// <param name="client">The client, from <see cref="TcpLinkEnd.Active(string, int, int, string)"/>.</param>
        /// <param name="server">The server, from <see cref="TcpLinkEnd.Passive(string, int, int, string)"/>.</param>
        /// <param name="registers">The registers, from <see cref="ModbusRegisters.Create"/>.</param>
        /// <returns>The link.</returns>
        /// <exception cref="PortalException">
        /// <see cref="PortalErrorCode.InvalidParams"/> when the name breaks its rule, a part is missing or both ends hold one address.
        /// </exception>
        public static ModbusLinkSpecification Create(string? name, TcpLinkEnd? client, TcpLinkEnd? server, ModbusRegisters? registers)
        {
            var linkName = CommunicationName.Parse(name, "name");

            if (client == null || server == null || registers == null)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, "A Modbus TCP link needs a client, a server and the registers it moves");
            }

            if (client.Address.Value == server.Address.Value)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"Client and server are both {client.Address}: a link joins two PLCs, and each must have its own address");
            }

            return new ModbusLinkSpecification(linkName, client, server, registers);
        }
    }
}
