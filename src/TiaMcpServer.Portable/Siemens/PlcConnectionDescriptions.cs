using System;
using System.Linq;

namespace TiaMcpServer.Siemens
{
    /// <summary>Writes a PLC connection as the one line <c>GetPlcConnections</c> lists, its ID always with its base.</summary>
    /// <remarks>
    /// Names, addresses and TSAPs come from the project, which is data nobody here vouches for. Each is written on one
    /// line (<see cref="ProjectText.MakeOneLine"/>), and the column separator inside one is written as <c>/</c>: a project can
    /// neither add a line to the list nor shift the columns of the one it is in.
    /// </remarks>
    public static class PlcConnectionDescriptions
    {
        /// <summary>The separator between the columns of a line.</summary>
        public const char ColumnSeparator = '|';

        /// <summary>What is written for an end of a kind that has no connection ID, such as an HMI connection.</summary>
        public const string NoId = "-";

        /// <summary>What is written when TIA Portal gave an ID no instruction can take.</summary>
        public const string UnreadableId = "unreadable (check it in TIA Portal's Connections table)";

        private const char SeparatorStandIn = '/';

        /// <summary>Describes a connection as one line, seen from the PLC it was read from.</summary>
        /// <param name="connection">The connection.</param>
        /// <returns>Name, kind, validity, the two ends and which establishes it: six columns separated by <c>|</c>.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="connection"/> is null.</exception>
        public static string DescribeLine(PlcConnectionSummary connection)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            var establishes = connection.Ends.IsLocalActive ? "local establishes" : "partner establishes or none";

            return $"{FormatField(connection.Name)} | {FormatField(connection.Kind)} | {(connection.IsValid ? "valid" : "NOT valid")} | "
                + $"{DescribeEnd(connection.Ends.Local)} | {DescribeEnd(connection.Ends.Partner)} | {establishes}";
        }

        /// <summary>Describes one end: ID, device, address and TSAP or port.</summary>
        /// <param name="end">The end.</param>
        /// <returns>E.g. <c>ID 16#0100 (W#16#0100 in SCL) PLC_1 192.168.0.1 TSAP SIMATIC-ACC10001</c>.</returns>
        /// <remarks>
        /// The ID comes first, before any text from the project: a device named <c>PLC_2 ID 16#0001</c> would otherwise
        /// put a false ID ahead of the real one, and a reader taking the first would program the wrong connection.
        /// </remarks>
        /// <exception cref="ArgumentNullException">When <paramref name="end"/> is null.</exception>
        public static string DescribeEnd(PlcConnectionEnd end)
        {
            if (end == null)
            {
                throw new ArgumentNullException(nameof(end));
            }

            var fields = new[] { "ID " + DescribeId(end), FormatField(end.Device), FormatField(end.Address), FormatField(end.Addressing) };

            // Empty fields are left out, not left as double spaces: a reader splitting on spaces would shift every column after one.
            return string.Join(" ", fields.Where(field => !string.IsNullOrWhiteSpace(field)).Select(field => field.Trim()));
        }

        /// <summary>Describes the ID of one end, never without its base.</summary>
        /// <param name="end">The end.</param>
        /// <returns>The ID, <see cref="NoId"/> or <see cref="UnreadableId"/>.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="end"/> is null.</exception>
        public static string DescribeId(PlcConnectionEnd end)
        {
            if (end == null)
            {
                throw new ArgumentNullException(nameof(end));
            }

            if (end.IsConnectionIdUnreadable)
            {
                return UnreadableId;
            }

            return end.ConnectionId?.ToString() ?? NoId;
        }

        /// <summary>Writes a value from the project as one column: one line, and no column separator in it.</summary>
        /// <param name="text">The value, e.g. a device name.</param>
        /// <returns>The value, safe to put between separators.</returns>
        public static string FormatField(string? text)
        {
            return ProjectText.MakeOneLine(text).Replace(ColumnSeparator, SeparatorStandIn);
        }
    }
}
