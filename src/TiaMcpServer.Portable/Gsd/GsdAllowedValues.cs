using System;
using System.Globalization;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>Whether a value is among those a parameter allows, as the file writes them.</summary>
    /// <remarks>
    /// GSDML writes <c>0 1 2 3</c> or <c>0..255</c>, a PROFIBUS GSD <c>0-255</c> or <c>0,1,2</c>; both may mix single values
    /// and ranges. Empty allows every value of the type. Text that does not parse allows nothing: a rule nobody can read is
    /// not a permission.
    /// </remarks>
    public static class GsdAllowedValues
    {
        /// <summary>Tells whether a value is allowed.</summary>
        /// <param name="allowedValues">The allowed values as the file writes them.</param>
        /// <param name="value">The value.</param>
        /// <returns>True when it is allowed.</returns>
        public static bool Allows(string allowedValues, long value)
        {
            if (string.IsNullOrWhiteSpace(allowedValues))
            {
                return true;
            }

            return Tokens(allowedValues).Any(token => Covers(token, value));
        }

        private static string[] Tokens(string allowedValues)
        {
            return allowedValues.Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool Covers(string token, long value)
        {
            var dots = token.IndexOf("..", StringComparison.Ordinal);
            var dash = token.IndexOf('-', 1);
            var split = dots > 0 ? (dots, 2) : dash > 0 ? (dash, 1) : (-1, 0);

            if (split.Item1 < 0)
            {
                return TryNumber(token, out var single) && single == value;
            }

            return TryNumber(token.Substring(0, split.Item1), out var low)
                && TryNumber(token.Substring(split.Item1 + split.Item2), out var high)
                && value >= low && value <= high;
        }

        /// <summary>Reads a number as a device description writes it: decimal, or hexadecimal after <c>0x</c>.</summary>
        /// <param name="text">The text.</param>
        /// <param name="value">The number.</param>
        /// <returns>True when it is a number.</returns>
        public static bool TryNumber(string text, out long value)
        {
            var trimmed = (text ?? string.Empty).Trim();
            if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                return long.TryParse(trimmed.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
            }

            return long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
