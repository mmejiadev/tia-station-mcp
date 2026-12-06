using System;
using System.Globalization;
using System.Text;

namespace TiaMcpServer.Communications
{
    /// <summary>Writes the SCL of both ends of a TCP link: TSEND_C on the active PLC, TRCV_C on the passive one.</summary>
    /// <remarks>
    /// <para>
    /// The blocks follow the ones measured on 2026-12-04 between two PLCSIM Advanced controllers, where more than 5700
    /// messages arrived with no error once the link was up. What that measurement taught is written into them: LEN is 0
    /// because the data sits in an optimized block; the sender raises REQ again only when the previous job has finished
    /// (TSEND_C acts on a rising edge); CONT follows <c>enable</c>, so switching a block off closes its connection.
    /// </para>
    /// <para>
    /// Nothing is written to a project. The answer is source for WriteScl, which is guarded and backs up what it replaces,
    /// and the program still has to call the instance DB: <c>"Line1_Send_DB"(enable := TRUE, values := ...)</c>.
    /// </para>
    /// </remarks>
    public static class TcpLinkGenerator
    {
        private const string SendSuffix = "_Send";
        private const string ReceiveSuffix = "_Receive";
        private const string InstanceSuffix = "_DB";
        private const string Connection = "#conn";

        /// <summary>Writes both ends.</summary>
        /// <param name="link">The link, already checked by <see cref="TcpLinkSpecification.Create"/>.</param>
        /// <returns>The block for each PLC.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="link"/> is null.</exception>
        public static TcpLinkProgram Generate(TcpLinkSpecification link)
        {
            if (link == null)
            {
                throw new ArgumentNullException(nameof(link));
            }

            return new TcpLinkProgram(GenerateSender(link), GenerateReceiver(link));
        }

        private static GeneratedBlock GenerateSender(TcpLinkSpecification link)
        {
            var blockName = link.Name.Value + SendSuffix;
            var source = new StringBuilder()
                .Append(WriteHeader(blockName))
                .Append("   VAR_INPUT\n      enable : Bool;\n      values : ").Append(WriteArrayType(link.Values)).Append(";\n   END_VAR\n\n")
                .Append("   VAR_OUTPUT\n      sentCount : DInt;\n      isBusy : Bool;\n      lastErrorStatus : Word;\n      errorCount : DInt;\n   END_VAR\n\n")
                .Append("   VAR\n      send : TSEND_C;\n      conn : TCON_IP_v4;\n      buffer : ").Append(WriteArrayType(link.Values)).Append(";\n      req : Bool;\n   END_VAR\n\n")
                .Append("BEGIN\n")
                .Append(Describe(link, isActive: true))
                .Append(TconIpV4Scl.WriteAssignments(Connection, link.Active, link.Passive, isActive: true))
                .Append("\n\t// TSEND_C reads DATA until its job ends: the buffer changes only between jobs, so a message never mixes two cycles.\n")
                .Append("\tIF NOT #send.BUSY THEN\n\t   #buffer := #values;\n\tEND_IF;\n\n")
                .Append("\t// LEN is 0 because the data is in an optimized block.\n")
                .Append("\t#send(REQ := #req, CONT := #enable, LEN := 0, CONNECT := #conn, DATA := #buffer);\n\n")
                .Append("\tIF #send.DONE THEN\n\t   #sentCount := #sentCount + 1;\n\tEND_IF;\n\n")
                .Append(WriteErrorCounting("#send"))
                .Append("\n\t// TSEND_C sends on a rising edge of REQ: one edge each time the previous job has finished.\n")
                .Append("\t#req := #enable AND NOT #send.BUSY AND NOT #req;\n")
                .Append("\t#isBusy := #send.BUSY;\n")
                .Append("END_FUNCTION_BLOCK\n\n")
                .Append(WriteInstanceDb(blockName));

            return new GeneratedBlock(blockName, blockName + InstanceSuffix, source.ToString());
        }

        private static GeneratedBlock GenerateReceiver(TcpLinkSpecification link)
        {
            var blockName = link.Name.Value + ReceiveSuffix;
            var source = new StringBuilder()
                .Append(WriteHeader(blockName))
                .Append("   VAR_INPUT\n      enable : Bool;\n   END_VAR\n\n")
                .Append("   VAR_OUTPUT\n      values : ").Append(WriteArrayType(link.Values)).Append(";\n      receivedCount : DInt;\n      lastErrorStatus : Word;\n      errorCount : DInt;\n   END_VAR\n\n")
                .Append("   VAR\n      receive : TRCV_C;\n      conn : TCON_IP_v4;\n      buffer : ").Append(WriteArrayType(link.Values)).Append(";\n   END_VAR\n\n")
                .Append("BEGIN\n")
                .Append(Describe(link, isActive: false))
                .Append(TconIpV4Scl.WriteAssignments(Connection, link.Passive, link.Active, isActive: false))
                .Append("\n\t// LEN is 0 because the data is in an optimized block.\n")
                .Append("\t#receive(EN_R := #enable, CONT := #enable, LEN := 0, CONNECT := #conn, DATA := #buffer);\n\n")
                .Append("\tIF #receive.DONE THEN\n\t   #values := #buffer;\n\t   #receivedCount := #receivedCount + 1;\n\tEND_IF;\n\n")
                .Append(WriteErrorCounting("#receive"))
                .Append("END_FUNCTION_BLOCK\n\n")
                .Append(WriteInstanceDb(blockName));

            return new GeneratedBlock(blockName, blockName + InstanceSuffix, source.ToString());
        }

        private static string WriteHeader(string blockName)
        {
            return $"FUNCTION_BLOCK \"{blockName}\"\n{{ S7_Optimized_Access := 'TRUE' }}\nVERSION : 0.1\n";
        }

        private static string Describe(TcpLinkSpecification link, bool isActive)
        {
            var self = isActive ? link.Active : link.Passive;
            var partner = isActive ? link.Passive : link.Active;
            var role = isActive ? "Active end, sends" : "Passive end, receives";

            return $"\t// Generated by tia-station-mcp: TCP link {link.Name.Value}. {role}.\n"
                + $"\t// This PLC is {self.Address}, local port {DescribePort(self.LocalPort)}, connection ID {self.ConnectionId.SclLiteral}; "
                + $"its partner is {partner.Address}, port {DescribePort(partner.LocalPort)}.\n";
        }

        private static string WriteErrorCounting(string instruction)
        {
            return $"\tIF {instruction}.ERROR THEN\n\t   #lastErrorStatus := {instruction}.STATUS;\n\t   #errorCount := #errorCount + 1;\n\tEND_IF;\n";
        }

        private static string WriteInstanceDb(string blockName)
        {
            return $"DATA_BLOCK \"{blockName}{InstanceSuffix}\"\n{{ S7_Optimized_Access := 'TRUE' }}\nVERSION : 0.1\nNON_RETAIN\n\"{blockName}\"\n\nBEGIN\n\nEND_DATA_BLOCK\n";
        }

        private static string WriteArrayType(int values)
        {
            return "Array[0.." + (values - 1).ToString(CultureInfo.InvariantCulture) + "] of DInt";
        }

        private static string DescribePort(int port)
        {
            return port == CommunicationPorts.AnyPort ? "chosen by the CPU" : port.ToString(CultureInfo.InvariantCulture);
        }
    }
}
