using System.Globalization;

namespace TiaMcpServer.Gsd
{
    /// <summary>One <c>ExtUserPrmData</c> definition of a PROFIBUS GSD: a named parameter, its type, default and range.</summary>
    /// <remarks>
    /// <c>ExtUserPrmData = 1 "AS-i Slave Address"</c> then <c>Unsigned8 0 0-255</c>: the type (<c>Unsigned8</c>,
    /// <c>Signed16</c>, <c>Bit(3)</c>, <c>BitArea(4-6)</c>...), the default, and the range or the list of allowed values.
    /// </remarks>
    internal sealed class ProfibusParameterDefinition
    {
        public ProfibusParameterDefinition(string reference, string name)
        {
            Reference = reference;
            Name = name;
        }

        public string Reference { get; }

        public string Name { get; }

        public string DataType { get; private set; } = string.Empty;

        public int BitOffset { get; private set; }

        public int BitLength { get; private set; }

        public string DefaultValue { get; private set; } = string.Empty;

        public string AllowedValues { get; private set; } = string.Empty;

        public string TextReference { get; set; } = string.Empty;

        public void ReadTypeLine(string line)
        {
            var parts = line.Split(new[] { ' ', '\t' }, 3, System.StringSplitOptions.RemoveEmptyEntries);
            ReadType(parts.Length > 0 ? parts[0] : string.Empty);
            DefaultValue = parts.Length > 1 ? parts[1] : string.Empty;
            AllowedValues = parts.Length > 2 ? parts[2].Trim() : string.Empty;
        }

        private void ReadType(string type)
        {
            var open = type.IndexOf('(');
            DataType = open < 0 ? type : type.Substring(0, open);
            if (open < 0)
            {
                return;
            }

            var bits = type.Substring(open + 1).TrimEnd(')').Split('-');
            BitOffset = Number(bits[0]);
            BitLength = bits.Length > 1 ? Number(bits[1]) - BitOffset + 1 : 1;
        }

        private static int Number(string text)
        {
            return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
        }
    }
}
