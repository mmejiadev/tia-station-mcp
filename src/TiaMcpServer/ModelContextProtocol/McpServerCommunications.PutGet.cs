using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.Text.Json.Nodes;
using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>The PUT/GET generator. Like GenerateTcpLink it writes source and nothing else.</remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "GeneratePutGet"), Description("Generate the SCL of a PUT or GET job over an S7 connection already configured in TIA Portal (CreatePlcConnection; GetPlcConnections gives its local ID), and of the partner's data block. 'put' writes this PLC's values into the partner's DB; 'get' reads it. The job block goes to the PLC that runs it; the partner gets only the DB, written as DB <remoteDbNumber> with standard access, which PUT and GET need - WriteScl replaces a block with that number on the partner, after backing it up. The partner must also permit PUT/GET access from remote partners (CPU properties, Protection), or every job fails. While enable is TRUE the block runs one job after another. Returns both sources and writes nothing: pass local.scl to WriteScl on this PLC and partnerScl on the partner, call \"<name>_Put_DB\"(enable := TRUE, values := ...) or \"<name>_Get_DB\"(enable := TRUE), then CompileSoftware on both. Up to 40 DInt per job: 160 bytes, what one job is guaranteed to move with any S7-1200 or S7-1500 partner. The pattern was measured between two PLCSIM Advanced controllers.")]
        public static ResponsePutGet GeneratePutGet(
            [Description("name: what the block is named after, ASCII letters, digits and underscores, e.g. 'Recipe' gives Recipe_Put or Recipe_Get")] string name,
            [Description("connectionId: the configured S7 connection's local ID with its base, copied from GetPlcConnections: '16#0100' or 'W#16#0100'. A bare number is refused, because TIA Portal shows 16#0100 as 100")] string connectionId,
            [Description("area: put or get, the partner's DB number and how many DInt")] PutGetAreaArgument area)
        {
            // No Openness gate: this does string work only and never touches TIA Portal.
            try
            {
                var job = PutGetSpecification.Create(
                    name,
                    connectionId,
                    area == null ? null : PutGetArea.Create(PutGetArea.ParseOperation(area.Operation), area.RemoteDbNumber, area.Values));
                var program = PutGetGenerator.Generate(job);

                return new ResponsePutGet(program)
                {
                    Message = $"Generated {program.Local.BlockName}: {job.Area.Operation.ToString().ToUpperInvariant()} of {job.Area.Values} DInt "
                        + $"in the partner's {program.PartnerDbName}, over the S7 connection with local ID {job.ConnectionId}. Nothing has been written; "
                        + "pass local.scl to WriteScl on this PLC and partnerScl on the partner.",
                    Meta = new JsonObject
                    {
                        ["timestamp"] = DateTime.Now,
                        ["success"] = true
                    }
                };
            }
            catch (TiaMcpServer.Siemens.PortalException pex)
            {
                throw ToMcpException(pex, "Failed to generate the PUT/GET job");
            }
        }
    }
}
