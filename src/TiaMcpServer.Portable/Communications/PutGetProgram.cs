namespace TiaMcpServer.Communications
{
    /// <summary>A generated PUT or GET job: the block for the PLC that runs it and the data block its partner holds.</summary>
    public sealed class PutGetProgram
    {
        /// <summary>Creates the pair.</summary>
        /// <param name="local">The block for the PLC that runs the job.</param>
        /// <param name="partnerDbName">The partner's DB as TIA Portal names it, e.g. <c>DB31</c>.</param>
        /// <param name="partnerScl">The SCL of that DB, with standard access, for WriteScl on the partner.</param>
        public PutGetProgram(GeneratedBlock local, string partnerDbName, string partnerScl)
        {
            Local = local;
            PartnerDbName = partnerDbName;
            PartnerScl = partnerScl;
        }

        /// <summary>The block for the PLC that runs the job.</summary>
        public GeneratedBlock Local { get; }

        /// <summary>The partner's DB as TIA Portal names it, e.g. <c>DB31</c>.</summary>
        public string PartnerDbName { get; }

        /// <summary>The SCL of the partner's DB, with standard access and its number fixed, for WriteScl on the partner.</summary>
        public string PartnerScl { get; }
    }
}
