namespace TiaMcpServer.Communications
{
    /// <summary>The two halves of a generated Modbus TCP link: the client's block and the server's, with its registers.</summary>
    public sealed class ModbusLinkProgram
    {
        /// <summary>Creates the pair.</summary>
        /// <param name="client">The block for the client PLC, with MB_CLIENT.</param>
        /// <param name="server">The block for the server PLC, with MB_SERVER and the global DB holding its registers.</param>
        /// <param name="registersName">The server's register array as its program reads it, e.g. <c>"Press_Registers".registers</c>.</param>
        public ModbusLinkProgram(GeneratedBlock client, GeneratedBlock server, string registersName)
        {
            Client = client;
            Server = server;
            RegistersName = registersName;
        }

        /// <summary>The block for the client PLC, with MB_CLIENT.</summary>
        public GeneratedBlock Client { get; }

        /// <summary>The block for the server PLC, with MB_SERVER and the global DB holding its registers.</summary>
        public GeneratedBlock Server { get; }

        /// <summary>The server's register array as its program reads it: element 0 is 40001.</summary>
        public string RegistersName { get; }
    }
}
