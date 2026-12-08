using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.Text.Json.Nodes;
using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>The Modbus TCP generator. Like GenerateTcpLink it writes source and nothing else.</remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "GenerateModbusLink"), Description("Generate the SCL of both ends of a Modbus TCP link between two PLCs, from one description so each end names the other's real address and port: MB_CLIENT on the client PLC, MB_SERVER with a global DB of holding registers on the server PLC. The server answers only the client's address, not anyone who reaches the port. 'write' makes the client write the server's registers (values is an input of the client block); 'read' makes it read them (values is an output). While enable is TRUE the client sends one request after another; FALSE closes the connection. Returns both blocks and writes nothing: pass client.scl to WriteScl on the client PLC and server.scl on the server PLC, call \"<name>_Client_DB\"(enable := TRUE, ...) and \"<name>_Server_DB\"(enable := TRUE), then CompileSoftware. The server program reads and writes its registers as \"<name>_Registers\".registers, element 0 being 40001. Server port 502 is the Modbus standard; ports the CPU keeps for itself (80, 102, 161, 443, 34962-34964) are refused. Connection IDs and ports must also be unique on each CPU, which this tool cannot see. The pattern was measured between two PLCSIM Advanced controllers.")]
        public static ResponseModbusLink GenerateModbusLink(
            [Description("name: what the blocks are named after, ASCII letters, digits and underscores, e.g. 'Press' gives Press_Client, Press_Server and Press_Registers")] string name,
            [Description("client: the PLC that connects and sends requests; port 0 lets its CPU choose (usual)")] TcpLinkEndArgument client,
            [Description("server: the PLC that listens and holds the registers; port is where it listens, usually 502")] TcpLinkEndArgument server,
            [Description("registers: which way they move, the first one and how many")] ModbusRegistersArgument registers)
        {
            // No Openness gate: this does string work only and never touches TIA Portal.
            try
            {
                var link = ModbusLinkSpecification.Create(
                    name,
                    client == null ? null : TcpLinkEnd.Active(client.Address, client.Port, client.ConnectionId, ModbusLinkSpecification.ClientRole),
                    server == null ? null : TcpLinkEnd.Passive(server.Address, server.Port, server.ConnectionId, ModbusLinkSpecification.ServerRole),
                    registers == null ? null : ModbusRegisters.Create(ModbusRegisters.ParseDirection(registers.Direction), registers.FirstRegister, registers.Count));

                return new ResponseModbusLink(ModbusLinkGenerator.Generate(link))
                {
                    Message = DescribeModbusLink(link),
                    Meta = new JsonObject
                    {
                        ["timestamp"] = DateTime.Now,
                        ["success"] = true
                    }
                };
            }
            catch (TiaMcpServer.Siemens.PortalException pex)
            {
                throw ToMcpException(pex, "Failed to generate the Modbus TCP link");
            }
        }

        private static string DescribeModbusLink(ModbusLinkSpecification link)
        {
            var registers = link.Registers;
            var verb = registers.Direction == ModbusDirection.Write ? "writes" : "reads";

            return $"Generated Modbus TCP link '{link.Name}': {link.Client.Address} {verb} {registers.Count} holding register(s) from "
                + $"{registers.DataAddress} on {link.Server.Address}, port {link.Server.LocalPort}. Nothing has been written; "
                + "pass each block's Scl to WriteScl on its PLC.";
        }
    }
}
