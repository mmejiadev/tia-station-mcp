using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>A PUT or GET job over an S7 connection configured in TIA Portal, and the partner's DB it moves.</summary>
    /// <remarks>
    /// Unlike the TCP and Modbus links, the connection is not set up by the program: it is configured in TIA Portal
    /// (CreatePlcConnection), and the program names it by the local ID GetPlcConnections reports. Only the PLC that runs
    /// the job is programmed; the partner needs the data block and the protection setting "Permit access with PUT/GET
    /// communication from remote partner", nothing else.
    /// </remarks>
    public sealed class PutGetSpecification
    {
        private PutGetSpecification(CommunicationName name, PlcConnectionId connectionId, PutGetArea area)
        {
            Name = name;
            ConnectionId = connectionId;
            Area = area;
        }

        /// <summary>The name the block is built from.</summary>
        public CommunicationName Name { get; }

        /// <summary>The local ID of the configured S7 connection, as GetPlcConnections reports it.</summary>
        public PlcConnectionId ConnectionId { get; }

        /// <summary>The partner's data the job moves.</summary>
        public PutGetArea Area { get; }

        /// <summary>Describes a job.</summary>
        /// <param name="name">The name the block is built from, e.g. <c>Recipe</c>.</param>
        /// <param name="connectionId">The connection's local ID with its base, as GetPlcConnections shows it: <c>16#0100</c> or <c>W#16#0100</c>.</param>
        /// <param name="area">The partner's data, from <see cref="PutGetArea.Create"/>.</param>
        /// <returns>The job.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value breaks its rule or the area is missing.</exception>
        public static PutGetSpecification Create(string? name, string? connectionId, PutGetArea? area)
        {
            var jobName = CommunicationName.Parse(name, "name");
            var id = PlcConnectionId.ParseWithBase(connectionId, "connectionId");

            if (area == null)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, "A PUT or GET job needs the partner's data block it moves");
            }

            return new PutGetSpecification(jobName, id, area);
        }
    }
}
