namespace TiaMcpServer.Communications
{
    /// <summary>The two halves of a generated TCP link: the block for the PLC that sends and the one for the PLC that receives.</summary>
    public sealed class TcpLinkProgram
    {
        /// <summary>Creates the pair.</summary>
        /// <param name="sender">The block for the active end, with TSEND_C.</param>
        /// <param name="receiver">The block for the passive end, with TRCV_C.</param>
        public TcpLinkProgram(GeneratedBlock sender, GeneratedBlock receiver)
        {
            Sender = sender;
            Receiver = receiver;
        }

        /// <summary>The block for the active end, with TSEND_C.</summary>
        public GeneratedBlock Sender { get; }

        /// <summary>The block for the passive end, with TRCV_C.</summary>
        public GeneratedBlock Receiver { get; }
    }
}
