using System;

namespace TiaMcpServer.Gsd
{
    /// <summary>One <c>Keyword = value</c> line of a PROFIBUS GSD file.</summary>
    internal sealed class ProfibusGsdKeyword
    {
        private ProfibusGsdKeyword(string key, string value)
        {
            Key = key;
            Value = value;
        }

        public string Key { get; }

        public string Value { get; }

        /// <summary>The value without its surrounding quotes.</summary>
        public string Text => Value.Length >= 2 && Value.StartsWith("\"") ? Value.Substring(1, Value.IndexOf('"', 1) < 0 ? Value.Length - 1 : Value.IndexOf('"', 1) - 1) : Value;

        public static ProfibusGsdKeyword? Parse(string line)
        {
            var equals = line.IndexOf('=');

            return equals <= 0 ? null : new ProfibusGsdKeyword(line.Substring(0, equals).Trim(), line.Substring(equals + 1).Trim());
        }

        public bool Is(string key)
        {
            return string.Equals(Key, key, StringComparison.OrdinalIgnoreCase);
        }

        public bool IsIndexed(string key, out int index)
        {
            index = -1;
            var open = Key.IndexOf('(');
            if (open < 0 || !string.Equals(Key.Substring(0, open).Trim(), key, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return int.TryParse(Key.Substring(open + 1).TrimEnd(')', ' '), out index);
        }
    }
}
