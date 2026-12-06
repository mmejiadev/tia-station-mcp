namespace TiaMcpServer.Siemens
{
    /// <summary>One end of a PLC connection: whose it is, where it answers, and how the program addresses it.</summary>
    public sealed class PlcConnectionEnd
    {
        /// <summary>Creates the end from what Openness gives for it.</summary>
        /// <param name="device">The device item at this end, e.g. <c>PLC_1</c>; empty when TIA Portal names none.</param>
        /// <param name="address">Its address on the connection's subnet.</param>
        /// <param name="opennessConnectionId">
        /// The connection ID as Openness gives it, hexadecimal with no prefix, e.g. <c>100</c>; empty for a kind that has
        /// none. Read by <see cref="PlcConnectionId.TryParseOpenness"/>, and never kept as text.
        /// </param>
        /// <param name="addressing">How the protocol tells the connection apart, e.g. <c>TSAP SIMATIC-ACC10001</c> or <c>port 2000</c>.</param>
        public PlcConnectionEnd(string device, string address, string? opennessConnectionId, string addressing)
        {
            Device = device;
            Address = address;
            Addressing = addressing;

            if (string.IsNullOrEmpty(opennessConnectionId))
            {
                return;
            }

            IsConnectionIdUnreadable = !PlcConnectionId.TryParseOpenness(opennessConnectionId, out var connectionId);
            ConnectionId = connectionId;
        }

        /// <summary>The device item at this end.</summary>
        public string Device { get; }

        /// <summary>Its address on the connection's subnet.</summary>
        public string Address { get; }

        /// <summary>
        /// The ID the program's instructions use for this connection at this end; null for a kind that has none, and when
        /// <see cref="IsConnectionIdUnreadable"/>.
        /// </summary>
        public PlcConnectionId? ConnectionId { get; }

        /// <summary>
        /// Whether TIA Portal gave an ID that is not one an instruction can take. Kept apart from "no ID", so the caller is
        /// told to look in TIA Portal rather than told the connection has none.
        /// </summary>
        public bool IsConnectionIdUnreadable { get; }

        /// <summary>How the protocol tells the connection apart: a TSAP or a port.</summary>
        public string Addressing { get; }
    }
}
