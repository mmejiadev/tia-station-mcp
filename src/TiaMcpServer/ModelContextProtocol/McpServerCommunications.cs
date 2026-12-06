using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.Text.Json.Nodes;
using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>
    /// Generators for communication between PLCs. They write source and nothing else: no Openness, no project, no guard.
    /// What they return goes through WriteScl, which is guarded and backs up what it replaces.
    /// </remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "GenerateTcpLink"), Description("Generate the SCL of both ends of a TCP link between two PLCs, from one description so each end names the other's real address and port: TSEND_C with TCON_IP_v4 on the active PLC, which connects and sends, and TRCV_C on the passive one, which listens and receives. Each message carries 'values' DInt. Returns a block and its instance DB per PLC and writes nothing: pass sender.scl to WriteScl on the sending PLC and receiver.scl on the receiving one, call the instance DBs from the program (\"<name>_Send_DB\"(enable := TRUE, values := ...); \"<name>_Receive_DB\"(enable := TRUE)), then CompileSoftware. Uses the CPU's first PROFINET interface (X1, hardware identifier 64) and ports 1 to 49151, the range every S7-1200 and S7-1500 takes, except those the CPU keeps for itself (80, 102, 161, 443, 34962-34964), refused because listening on them fails with 16#80A2. The pattern was measured between two PLCSIM Advanced controllers. Port numbers must also be unique on each CPU, which this tool cannot see.")]
        public static ResponseTcpLink GenerateTcpLink(
            [Description("name: what the blocks are named after, ASCII letters, digits and underscores, e.g. 'Line1' gives Line1_Send and Line1_Receive")] string name,
            [Description("active: the PLC that connects and sends")] TcpLinkEndArgument active,
            [Description("passive: the PLC that listens and receives")] TcpLinkEndArgument passive,
            [Description("values: how many DInt each message carries, 1 to 2048")] int values)
        {
            // No Openness gate: this does string work only and never touches TIA Portal.
            try
            {
                var link = TcpLinkSpecification.Create(
                    name,
                    active == null ? null : TcpLinkEnd.Active(active.Address, active.Port, active.ConnectionId),
                    passive == null ? null : TcpLinkEnd.Passive(passive.Address, passive.Port, passive.ConnectionId),
                    values);

                return new ResponseTcpLink(TcpLinkGenerator.Generate(link))
                {
                    Message = $"Generated TCP link '{link.Name}': {link.Active.Address} sends {link.Values} DInt to {link.Passive.Address}, "
                        + $"port {link.Passive.LocalPort}. Nothing has been written; pass each block's Scl to WriteScl on its PLC.",
                    Meta = new JsonObject
                    {
                        ["timestamp"] = DateTime.Now,
                        ["success"] = true
                    }
                };
            }
            catch (TiaMcpServer.Siemens.PortalException pex)
            {
                throw ToMcpException(pex, "Failed to generate the TCP link");
            }
        }
    }
}
