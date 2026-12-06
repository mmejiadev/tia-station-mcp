using TiaMcpServer.Communications;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>The SCL of both ends of a TCP link, not yet written anywhere.</summary>
    public sealed class ResponseTcpLink : ResponseMessage
    {
        /// <summary>Creates the response.</summary>
        /// <param name="program">The two generated blocks.</param>
        public ResponseTcpLink(TcpLinkProgram program)
        {
            Sender = program.Sender;
            Receiver = program.Receiver;
        }

        /// <summary>The block for the PLC that sends: its SCL goes to that PLC with WriteScl.</summary>
        public GeneratedBlock Sender { get; }

        /// <summary>The block for the PLC that receives: its SCL goes to that PLC with WriteScl.</summary>
        public GeneratedBlock Receiver { get; }
    }
}
