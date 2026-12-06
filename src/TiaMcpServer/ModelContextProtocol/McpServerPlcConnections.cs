using ModelContextProtocol;
using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.Linq;
using System.Text.Json.Nodes;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>
    /// The configured connections of a PLC. The write that goes with this read, <c>CreatePlcConnection</c>, lives in the
    /// file that changes things, like every write.
    /// </remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "GetPlcConnections"), Description("List a PLC's configured connections (the Connections table of Devices & networks): S7, TCP, ISO-on-TCP, HMI and any other kind, each with its name, whether TIA Portal reports it valid, both ends' connection ID (first, ahead of any name from the project), device, address and TSAP or port, and which end establishes it. Each ID is given with its base and the literal to write, e.g. 16#0100 (W#16#0100 in SCL): TIA Portal shows IDs in hexadecimal, and the same digits read as decimal name another connection. The local ID is the one this PLC's instructions take: PUT, GET, BSEND and BRCV on an S7 connection, TSEND and TRCV on TCP and ISO-on-TCP. Read from the partner, the same connection shows with the ends swapped. Needs TIA Portal V21.")]
        public static ResponsePlcConnections GetPlcConnections(
            [Description("plcPath: the PLC's software, e.g. 'PLC_1'")] string plcPath)
        {
            // One Openness call at a time. See OpennessGate: two of them really do interleave.
            using var openness = OpennessGate.Enter();

            if (!TiaMcpServer.Siemens.Portal.CanUsePlcConnections)
            {
                throw new McpException("Reading connections between PLCs needs TIA Portal V21.", McpErrorCode.InvalidParams);
            }

            try
            {
                var connections = Portal.GetPlcConnections(plcPath);

                return new ResponsePlcConnections(connections.Select(PlcConnectionDescriptions.DescribeLine).ToList())
                {
                    Message = connections.Count == 0
                        ? $"'{plcPath}' has no configured connection"
                        : $"'{plcPath}' has {connections.Count} configured connection(s)",
                    Meta = new JsonObject
                    {
                        ["timestamp"] = DateTime.Now,
                        ["success"] = true
                    }
                };
            }
            catch (TiaMcpServer.Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to read the connections of '{plcPath}'");
            }
        }
    }
}
