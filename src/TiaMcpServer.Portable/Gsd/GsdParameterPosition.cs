namespace TiaMcpServer.Gsd
{
    /// <summary>Where a parameter sits in its record, and its data type.</summary>
    public sealed class GsdParameterPosition
    {
        /// <summary>Creates a position.</summary>
        /// <param name="byteOffset">The byte it starts at, from the start of the record.</param>
        /// <param name="bitOffset">The bit it starts at inside that byte, 0 for a whole byte or more.</param>
        /// <param name="bitLength">Its width in bits, for a bit or a bit area; 0 when the data type sets the width.</param>
        /// <param name="dataType">The data type the file gives, e.g. <c>Unsigned8</c>, <c>Bit</c>, <c>BitArea</c>.</param>
        public GsdParameterPosition(int byteOffset, int bitOffset, int bitLength, string dataType)
        {
            ByteOffset = byteOffset;
            BitOffset = bitOffset;
            BitLength = bitLength;
            DataType = dataType ?? string.Empty;
        }

        /// <summary>The byte it starts at, from the start of the record.</summary>
        public int ByteOffset { get; }

        /// <summary>The bit it starts at inside that byte.</summary>
        public int BitOffset { get; }

        /// <summary>Its width in bits for a bit or a bit area; 0 when the data type sets the width.</summary>
        public int BitLength { get; }

        /// <summary>The data type the file gives.</summary>
        public string DataType { get; }
    }
}
