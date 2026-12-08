using System;
using System.Text;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>Writes the SCL of both ends of a Modbus TCP link: MB_CLIENT on one PLC, MB_SERVER and its registers on the other.</summary>
    /// <remarks>
    /// <para>
    /// The blocks follow the ones measured on 2026-12-06 between two PLCSIM Advanced controllers, writing four registers
    /// one way and reading four the other, each request checked in the PLC in the cycle it completed: none wrong. What that
    /// taught is written into them: REQ is level-triggered, so while <c>enable</c> holds the client sends one request after
    /// another, and DISCONNECT follows it to close the connection; MB_DATA_PTR may point at the block's own static buffer,
    /// which a write refreshes only while no request runs; MB_HOLD_REG is a global DB, as the help requires.
    /// </para>
    /// <para>
    /// The server answers only the client's address. Nothing is written to a project; the answer is source for WriteScl.
    /// </para>
    /// </remarks>
    public static class ModbusLinkGenerator
    {
        private const string ClientSuffix = "_Client";
        private const string ServerSuffix = "_Server";
        private const string RegistersSuffix = "_Registers";
        private const string RegisterType = "Word";
        private const string Connection = "#conn";

        /// <summary>Writes both ends.</summary>
        /// <param name="link">The link, already checked by <see cref="ModbusLinkSpecification.Create"/>.</param>
        /// <returns>The block for each PLC.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="link"/> is null.</exception>
        public static ModbusLinkProgram Generate(ModbusLinkSpecification link)
        {
            if (link == null)
            {
                throw new ArgumentNullException(nameof(link));
            }

            return new ModbusLinkProgram(GenerateClient(link), GenerateServer(link), $"\"{RegistersDbName(link)}\".registers");
        }

        private static GeneratedBlock GenerateClient(ModbusLinkSpecification link)
        {
            var blockName = link.Name.Value + ClientSuffix;
            var registers = link.Registers;
            var buffer = SclBlocks.WriteArrayType(registers.Count, RegisterType);
            var source = new StringBuilder()
                .Append(SclBlocks.WriteHeader(blockName))
                .Append(WriteClientInterface(registers.Direction, buffer))
                .Append("   VAR\n      client : MB_CLIENT;\n      conn : TCON_IP_v4;\n      buffer : ").Append(buffer).Append(";\n   END_VAR\n\n")
                .Append("BEGIN\n")
                .Append(DescribeClient(link))
                .Append(TconIpV4Scl.WriteAssignments(Connection, link.Client, link.Server, isActive: true))
                .Append(WriteBufferRefresh(registers.Direction))
                .Append("\n\t// REQ is level-triggered: while enable holds, one request follows another. DISCONNECT closes the connection when it drops.\n")
                .Append("\t#client(REQ := #enable, DISCONNECT := NOT #enable, MB_MODE := ").Append(SclBlocks.FormatNumber(registers.Mode))
                .Append(", MB_DATA_ADDR := ").Append(SclBlocks.FormatNumber(registers.DataAddress))
                .Append(", MB_DATA_LEN := ").Append(SclBlocks.FormatNumber(registers.Count))
                .Append(",\n\t        MB_DATA_PTR := #buffer, CONNECT := #conn);\n\n")
                .Append("\tIF #client.DONE THEN\n").Append(WriteResultCopy(registers.Direction)).Append("\t   #doneCount := #doneCount + 1;\n\tEND_IF;\n\n")
                .Append(SclBlocks.WriteErrorCounting("#client"))
                .Append("\n\t#isBusy := #client.BUSY;\n")
                .Append("END_FUNCTION_BLOCK\n\n")
                .Append(SclBlocks.WriteInstanceDb(blockName));

            return new GeneratedBlock(blockName, blockName + SclBlocks.InstanceSuffix, source.ToString());
        }

        private static GeneratedBlock GenerateServer(ModbusLinkSpecification link)
        {
            var blockName = link.Name.Value + ServerSuffix;
            var source = new StringBuilder()
                .Append(WriteRegistersDb(link))
                .Append(SclBlocks.WriteHeader(blockName))
                .Append("   VAR_INPUT\n      enable : Bool;\n   END_VAR\n\n")
                .Append("   VAR_OUTPUT\n      writtenCount : DInt;\n      readCount : DInt;\n      lastErrorStatus : Word;\n      errorCount : DInt;\n   END_VAR\n\n")
                .Append("   VAR\n      server : MB_SERVER;\n      conn : TCON_IP_v4;\n   END_VAR\n\n")
                .Append("BEGIN\n")
                .Append(DescribeServer(link))
                .Append(TconIpV4Scl.WriteAssignments(Connection, link.Server, link.Client, isActive: false))
                .Append("\n\t#server(DISCONNECT := NOT #enable, MB_HOLD_REG := \"").Append(RegistersDbName(link)).Append("\".registers, CONNECT := #conn);\n\n")
                .Append("\t// NDR: the client has written registers; DR: it has read them.\n")
                .Append("\tIF #server.NDR THEN\n\t   #writtenCount := #writtenCount + 1;\n\tEND_IF;\n\n")
                .Append("\tIF #server.DR THEN\n\t   #readCount := #readCount + 1;\n\tEND_IF;\n\n")
                .Append(SclBlocks.WriteErrorCounting("#server"))
                .Append("END_FUNCTION_BLOCK\n\n")
                .Append(SclBlocks.WriteInstanceDb(blockName));

            return new GeneratedBlock(blockName, blockName + SclBlocks.InstanceSuffix, source.ToString());
        }

        private static string WriteClientInterface(ModbusDirection direction, string buffer)
        {
            var outputs = "      doneCount : DInt;\n      isBusy : Bool;\n      lastErrorStatus : Word;\n      errorCount : DInt;\n   END_VAR\n\n";

            return direction switch
            {
                ModbusDirection.Write => $"   VAR_INPUT\n      enable : Bool;\n      values : {buffer};\n   END_VAR\n\n   VAR_OUTPUT\n{outputs}",
                ModbusDirection.Read => $"   VAR_INPUT\n      enable : Bool;\n   END_VAR\n\n   VAR_OUTPUT\n      values : {buffer};\n{outputs}",
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }

        private static string WriteBufferRefresh(ModbusDirection direction)
        {
            return direction switch
            {
                ModbusDirection.Write => "\n\t// MB_CLIENT reads the buffer until its request ends: it changes only between requests, so one never mixes two cycles.\n"
                    + "\tIF NOT #client.BUSY THEN\n\t   #buffer := #values;\n\tEND_IF;\n",
                ModbusDirection.Read => string.Empty,
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }

        private static string WriteResultCopy(ModbusDirection direction)
        {
            return direction switch
            {
                ModbusDirection.Write => string.Empty,
                ModbusDirection.Read => "\t   #values := #buffer;\n",
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }

        private static string WriteRegistersDb(ModbusLinkSpecification link)
        {
            return $"DATA_BLOCK \"{RegistersDbName(link)}\"\n{{ S7_Optimized_Access := 'TRUE' }}\nVERSION : 0.1\nNON_RETAIN\n"
                + $"   VAR\n      registers : {SclBlocks.WriteArrayType(link.Registers.ServerRegisterCount, RegisterType)};\n   END_VAR\n\n"
                + "BEGIN\n\nEND_DATA_BLOCK\n\n";
        }

        private static string DescribeClient(ModbusLinkSpecification link)
        {
            var registers = link.Registers;
            var verb = registers.Direction == ModbusDirection.Write ? "writes" : "reads";

            return $"\t// Generated by tia-station-mcp: Modbus TCP link {link.Name.Value}. Client, {verb} holding registers "
                + $"{SclBlocks.FormatNumber(registers.DataAddress)} to {SclBlocks.FormatNumber(registers.DataAddress + registers.Count - 1)} of the server.\n"
                + $"\t// This PLC is {link.Client.Address}, local port {SclBlocks.DescribePort(link.Client.LocalPort)}, connection ID {link.Client.ConnectionId.SclLiteral}; "
                + $"the server is {link.Server.Address}, port {SclBlocks.FormatNumber(link.Server.LocalPort)}.\n";
        }

        private static string DescribeServer(ModbusLinkSpecification link)
        {
            return $"\t// Generated by tia-station-mcp: Modbus TCP link {link.Name.Value}. Server; element 0 of \"{RegistersDbName(link)}\".registers is 40001.\n"
                + $"\t// This PLC is {link.Server.Address}, listening on port {SclBlocks.FormatNumber(link.Server.LocalPort)}, connection ID {link.Server.ConnectionId.SclLiteral}; "
                + $"it answers only the client at {link.Client.Address}.\n";
        }

        private static string RegistersDbName(ModbusLinkSpecification link)
        {
            return link.Name.Value + RegistersSuffix;
        }
    }
}
