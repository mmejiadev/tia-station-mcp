using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>The SCL of a PUT or GET job and of the partner's data block, not yet written anywhere.</summary>
    public sealed class ResponsePutGet : ResponseMessage
    {
        /// <summary>Creates the response.</summary>
        /// <param name="program">The job's block and the partner's DB.</param>
        public ResponsePutGet(PutGetProgram program)
        {
            Local = program.Local;
            PartnerDbName = program.PartnerDbName;
            PartnerScl = program.PartnerScl;
        }

        /// <summary>The block for the PLC that runs the job: its SCL goes to that PLC with WriteScl.</summary>
        public GeneratedBlock Local { get; }

        /// <summary>The partner's DB as TIA Portal will name it, e.g. <c>DB31</c>.</summary>
        public string PartnerDbName { get; }

        /// <summary>The SCL of the partner's DB: it goes to the partner with WriteScl.</summary>
        public string PartnerScl { get; }
    }
}
