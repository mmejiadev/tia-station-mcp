using System.Globalization;

namespace TiaMcpServer.Siemens
{
    /// <summary>
    /// The ID a program's instructions use for a configured connection: <c>ID</c> on PUT, GET, BSEND, BRCV, TSEND and TRCV.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Openness gives the ID as text, and that text is <b>hexadecimal with no prefix</b>. Measured 2026-12-04 on TIA Portal
    /// V21: the first S7 connection reads <c>100</c>, and PUT and GET over it work with <c>ID := W#16#0100</c> and fail
    /// with STATUS 1 on every call with <c>ID := 100</c>, which is 16#64. Ten connections made in a row read 100 to 109
    /// and then <c>10A</c>, for TCP connections as for S7 ones: they share one numbering, and it is hexadecimal.
    /// </para>
    /// <para>
    /// Passing that text on unchanged is the mistake this type exists to stop. A bare <c>100</c> reads as decimal to
    /// anyone writing SCL, and the program it produces compiles, downloads and fails in silence. So the ID is read once,
    /// strictly, and only ever shown with its base: <c>16#0100</c>, and the literal to write, <c>W#16#0100</c>.
    /// </para>
    /// <para>
    /// The range is the one the V21 help gives for every instruction that takes a connection ID: W#16#0001 to W#16#0FFF.
    /// Text that is not one to four hexadecimal digits in that range is refused rather than guessed at: a value the
    /// instructions cannot take is no ID a program can use, and a server that echoed it would hand an unknown string
    /// from a project file straight to the caller.
    /// </para>
    /// </remarks>
    public sealed class PlcConnectionId
    {
        /// <summary>The lowest ID an instruction accepts.</summary>
        public const int Minimum = 0x0001;

        /// <summary>The highest ID an instruction accepts, W#16#0FFF.</summary>
        public const int Maximum = 0x0FFF;

        private const int MaximumDigits = 4;
        private const string BasePrefix = "16#";
        private const string WordPrefix = "W#16#";

        private PlcConnectionId(int value)
        {
            Value = value;
        }

        /// <summary>The ID as a number, e.g. 256 for TIA Portal's <c>100</c>.</summary>
        public int Value { get; }

        /// <summary>The ID with its base, as TIA Portal's help writes a WORD: <c>16#0100</c>.</summary>
        public string Hexadecimal => "16#" + Value.ToString("X4", CultureInfo.InvariantCulture);

        /// <summary>The literal to write in SCL for the instruction's <c>ID</c>: <c>W#16#0100</c>.</summary>
        public string SclLiteral => "W#16#" + Value.ToString("X4", CultureInfo.InvariantCulture);

        /// <summary>Reads the ID as Openness gives it: hexadecimal digits with no prefix.</summary>
        /// <param name="text">The text, e.g. <c>100</c> or <c>10A</c>.</param>
        /// <param name="id">The ID, or null when the text is not one.</param>
        /// <returns>True when the text is one to four hexadecimal digits naming an ID from 16#0001 to 16#0FFF.</returns>
        public static bool TryParseOpenness(string? text, out PlcConnectionId? id)
        {
            id = null;

            if (text == null || text.Length == 0 || text.Length > MaximumDigits || !IsHexadecimal(text))
            {
                return false;
            }

            var value = int.Parse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

            if (value < Minimum || value > Maximum)
            {
                return false;
            }

            id = new PlcConnectionId(value);
            return true;
        }

        /// <summary>Reads an ID a caller copied from TIA Portal or GetPlcConnections, which must carry its base.</summary>
        /// <remarks>
        /// A bare number is refused, not read as decimal or as hexadecimal: the digits TIA Portal shows, <c>100</c>, are
        /// 16#0100, and a caller who passes them as a number gets 16#0064 and a job that fails on every call. Requiring
        /// the base leaves one reading. The refused text is not echoed.
        /// </remarks>
        /// <param name="text"><c>16#0100</c> or <c>W#16#0100</c>: one to four hexadecimal digits after the prefix.</param>
        /// <param name="what">The field, for the message, e.g. <c>connectionId</c>.</param>
        /// <returns>The ID.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> without a base, or outside W#16#0001 to W#16#0FFF.</exception>
        public static PlcConnectionId ParseWithBase(string? text, string what)
        {
            var digits = StripPrefix(text);

            if (digits == null || !TryParseOpenness(digits, out var id))
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} must be written with its base, as GetPlcConnections shows it: 16#0100 or W#16#0100, from 16#0001 to 16#0FFF. "
                        + "A bare number is refused: TIA Portal's 100 is 16#0100, not 100");
            }

            return id!;
        }

        /// <summary>Makes an ID from a number a caller chose, for a connection the program itself sets up.</summary>
        /// <param name="value">The ID, from 1 to 4095.</param>
        /// <param name="what">What the ID is for, for the message, e.g. <c>active.connectionId</c>.</param>
        /// <returns>The ID.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> outside W#16#0001 to W#16#0FFF.</exception>
        public static PlcConnectionId Create(int value, string what)
        {
            if (value < Minimum || value > Maximum)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} must be a connection ID from {Minimum} to {Maximum} (W#16#0001 to W#16#0FFF), the range every instruction takes; got {value}");
            }

            return new PlcConnectionId(value);
        }

        /// <summary>Renders the ID with its base and the SCL literal: <c>16#0100 (W#16#0100 in SCL)</c>.</summary>
        /// <returns>The ID, never without its base.</returns>
        public override string ToString()
        {
            return $"{Hexadecimal} ({SclLiteral} in SCL)";
        }

        private static string? StripPrefix(string? text)
        {
            if (text == null)
            {
                return null;
            }

            if (text.StartsWith(WordPrefix, System.StringComparison.Ordinal))
            {
                return text.Substring(WordPrefix.Length);
            }

            return text.StartsWith(BasePrefix, System.StringComparison.Ordinal) ? text.Substring(BasePrefix.Length) : null;
        }

        // The digits are checked here rather than left to the flags given to int.Parse, so what an ID may hold is stated
        // in one place: the sixteen digits, and no sign, white space or prefix.
        private static bool IsHexadecimal(string text)
        {
            foreach (var character in text)
            {
                var isDigit = character >= '0' && character <= '9';
                var isUpper = character >= 'A' && character <= 'F';
                var isLower = character >= 'a' && character <= 'f';

                if (!isDigit && !isUpper && !isLower)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
