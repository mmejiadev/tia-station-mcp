using System.Collections.Generic;
using System.Text;

namespace TiaMcpServer.Gsd
{
    /// <summary>The logical lines of a PROFIBUS GSD file: comments removed, continued lines joined.</summary>
    /// <remarks>
    /// A line ends its value at a <c>;</c> outside double quotes, and a value ending in <c>\</c> continues on the next line.
    /// Keywords are case-insensitive in the specification, and the files show both <c>Order_Number</c> and <c>OrderNumber</c>.
    /// </remarks>
    internal static class ProfibusGsdLines
    {
        public static IReadOnlyList<string> Split(string text)
        {
            var lines = new List<string>();
            var pending = new StringBuilder();

            foreach (var raw in (text ?? string.Empty).Replace("\r", string.Empty).Split('\n'))
            {
                var line = WithoutComment(raw).Trim();
                var continues = line.EndsWith("\\");
                pending.Append(continues ? line.Substring(0, line.Length - 1).TrimEnd() + " " : line);

                if (continues)
                {
                    continue;
                }

                AddIfNotEmpty(lines, pending.ToString().Trim());
                pending.Clear();
            }

            AddIfNotEmpty(lines, pending.ToString().Trim());

            return lines;
        }

        private static void AddIfNotEmpty(List<string> lines, string line)
        {
            if (line.Length > 0)
            {
                lines.Add(line);
            }
        }

        private static string WithoutComment(string line)
        {
            var quoted = false;

            for (var index = 0; index < line.Length; index++)
            {
                quoted ^= line[index] == '"';
                if (line[index] == ';' && !quoted)
                {
                    return line.Substring(0, index);
                }
            }

            return line;
        }
    }
}
