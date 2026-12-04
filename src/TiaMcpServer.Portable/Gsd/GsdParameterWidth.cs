using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>How many bits a parameter occupies and whether it is signed, from its data type.</summary>
    /// <remarks>
    /// GSDML names signed integers <c>Integer8</c>..., a PROFIBUS GSD <c>Signed8</c>...; bits and bit areas carry their own
    /// width. A type not listed here (a float, a string, a time) is not encoded: the codec refuses it rather than write bytes
    /// it cannot read back. A bit or bit area that does not fit in its byte is refused too: none of TIA Portal V21's shipped
    /// GSDML files has one (checked 2026-12-04), so which bit order such an area would use is not known.
    /// </remarks>
    internal static class GsdParameterWidth
    {
        private static readonly Dictionary<string, (int Bits, bool Signed)> Types = new Dictionary<string, (int, bool)>(System.StringComparer.OrdinalIgnoreCase)
        {
            ["Unsigned8"] = (8, false), ["Unsigned16"] = (16, false), ["Unsigned32"] = (32, false),
            ["Integer8"] = (8, true), ["Integer16"] = (16, true), ["Integer32"] = (32, true),
            ["Signed8"] = (8, true), ["Signed16"] = (16, true), ["Signed32"] = (32, true)
        };

        private const int BitsPerByte = 8;

        public static (int Bits, bool Signed)? Of(GsdParameterPosition position)
        {
            if (position.DataType == "Bit")
            {
                return FitsInItsByte(position, 1) ? (1, false) : null;
            }

            if (position.DataType == "BitArea")
            {
                return position.BitLength > 0 && FitsInItsByte(position, position.BitLength) ? (position.BitLength, false) : null;
            }

            return Types.TryGetValue(position.DataType, out var width) ? width : null;
        }

        private static bool FitsInItsByte(GsdParameterPosition position, int bits)
        {
            return position.BitOffset >= 0 && position.BitOffset + bits <= BitsPerByte;
        }
    }
}
