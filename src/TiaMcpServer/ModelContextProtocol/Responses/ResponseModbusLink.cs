using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>The SCL of both ends of a Modbus TCP link, not yet written anywhere.</summary>
    public sealed class ResponseModbusLink : ResponseMessage
    {
        /// <summary>Creates the response.</summary>
        /// <param name="program">The two generated blocks.</param>
        public ResponseModbusLink(ModbusLinkProgram program)
        {
            Client = program.Client;
            Server = program.Server;
            Registers = program.RegistersName;
        }

        /// <summary>The block for the client PLC: its SCL goes to that PLC with WriteScl.</summary>
        public GeneratedBlock Client { get; }

        /// <summary>The block for the server PLC, with the DB holding its registers: its SCL goes to that PLC with WriteScl.</summary>
        public GeneratedBlock Server { get; }

        /// <summary>The server's register array as its program reads and writes it; element 0 is 40001.</summary>
        public string Registers { get; }
    }
}
