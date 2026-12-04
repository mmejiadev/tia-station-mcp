using System;
using System.Collections.Generic;
using System.Globalization;

namespace TiaMcpServer.Gsd
{
    /// <summary>The input and output sizes a PROFIBUS module's configuration identifier bytes declare.</summary>
    /// <remarks>
    /// IEC 61158 identifier bytes. General format: bits 5-4 direction (01 input, 10 output, 11 both), bit 6 words, bits 3-0
    /// length minus one. Special format (bits 5-4 zero): bits 7-6 say which length bytes follow (01 input, 10 output, 11
    /// output then input), bits 3-0 how many manufacturer bytes come after them; each length byte holds the length minus one
    /// in bits 5-0 and words in bit 6. Checked against SIEM8139.GSD: <c>0x41,0x40,0x00</c> is "1 Word In".
    /// </remarks>
    public static class ProfibusConfigBytes
    {
        /// <summary>Decodes the identifier bytes of one module.</summary>
        /// <param name="bytes">The bytes as the file writes them, e.g. <c>0xC1,0x1F,0x1F,0x00</c>.</param>
        /// <returns>Input bytes and output bytes; <c>null</c> sizes when the bytes do not decode.</returns>
        public static (int? Input, int? Output) Decode(string bytes)
        {
            var values = Parse(bytes);
            if (values == null)
            {
                return (null, null);
            }

            int input = 0, output = 0, position = 0;
            while (position < values.Count)
            {
                if (!Step(values, ref position, ref input, ref output))
                {
                    return (null, null);
                }
            }

            return (input, output);
        }

        private static bool Step(IReadOnlyList<int> values, ref int position, ref int input, ref int output)
        {
            var identifier = values[position++];
            var direction = (identifier >> 4) & 0x3;
            if (direction != 0)
            {
                var size = ((identifier & 0xF) + 1) * ((identifier & 0x40) != 0 ? 2 : 1);
                input += (direction & 1) != 0 ? size : 0;
                output += (direction & 2) != 0 ? size : 0;
                return true;
            }

            return StepSpecial(values, identifier, ref position, ref input, ref output);
        }

        private static bool StepSpecial(IReadOnlyList<int> values, int identifier, ref int position, ref int input, ref int output)
        {
            var follows = (identifier >> 6) & 0x3;
            var lengths = ((follows & 2) != 0 ? 1 : 0) + ((follows & 1) != 0 ? 1 : 0);
            if (position + lengths + (identifier & 0xF) > values.Count)
            {
                return false;
            }

            output += (follows & 2) != 0 ? LengthOf(values[position++]) : 0;
            input += (follows & 1) != 0 ? LengthOf(values[position++]) : 0;
            position += identifier & 0xF;

            return true;
        }

        private static int LengthOf(int lengthByte)
        {
            return ((lengthByte & 0x3F) + 1) * ((lengthByte & 0x40) != 0 ? 2 : 1);
        }

        private static List<int>? Parse(string bytes)
        {
            var parts = (bytes ?? string.Empty).Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var values = new List<int>();

            foreach (var part in parts)
            {
                var hex = part.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
                if (!int.TryParse(hex ? part.Substring(2) : part, hex ? NumberStyles.HexNumber : NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < 0 || value > 255)
                {
                    return null;
                }

                values.Add(value);
            }

            return values.Count == 0 ? null : values;
        }
    }
}
