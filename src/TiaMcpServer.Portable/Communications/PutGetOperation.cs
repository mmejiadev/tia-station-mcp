namespace TiaMcpServer.Communications
{
    /// <summary>What an S7 job does with the partner's data block.</summary>
    public enum PutGetOperation
    {
        /// <summary>PUT: write this PLC's values into the partner's DB.</summary>
        Put,

        /// <summary>GET: read the partner's DB into this PLC.</summary>
        Get
    }
}
