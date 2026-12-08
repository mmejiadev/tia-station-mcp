using System.Globalization;

namespace TiaMcpServer.Communications
{
    /// <summary>The pieces of SCL every communication generator writes the same way.</summary>
    /// <remarks>
    /// Every name these pieces take is a <see cref="CommunicationName"/> with a fixed suffix, and every number comes from a
    /// type that has checked it, so nothing a caller typed reaches the source as free text.
    /// </remarks>
    internal static class SclBlocks
    {
        /// <summary>The suffix of every generated instance DB: <c>Line1_Send</c> is called through <c>Line1_Send_DB</c>.</summary>
        internal const string InstanceSuffix = "_DB";

        /// <summary>The start of an optimized function block.</summary>
        /// <param name="blockName">The block's name.</param>
        /// <returns>The header, up to the first declaration section.</returns>
        internal static string WriteHeader(string blockName)
        {
            return $"FUNCTION_BLOCK \"{blockName}\"\n{{ S7_Optimized_Access := 'TRUE' }}\nVERSION : 0.1\n";
        }

        /// <summary>The instance DB of a function block, named after it.</summary>
        /// <param name="blockName">The function block's name.</param>
        /// <returns>The DB's source.</returns>
        internal static string WriteInstanceDb(string blockName)
        {
            return $"DATA_BLOCK \"{blockName}{InstanceSuffix}\"\n{{ S7_Optimized_Access := 'TRUE' }}\nVERSION : 0.1\nNON_RETAIN\n\"{blockName}\"\n\nBEGIN\n\nEND_DATA_BLOCK\n";
        }

        /// <summary>Counts an instruction's errors and keeps the last STATUS, in <c>#errorCount</c> and <c>#lastErrorStatus</c>.</summary>
        /// <param name="instruction">The instruction's instance, e.g. <c>#send</c>.</param>
        /// <returns>The statement.</returns>
        internal static string WriteErrorCounting(string instruction)
        {
            return $"\tIF {instruction}.ERROR THEN\n\t   #lastErrorStatus := {instruction}.STATUS;\n\t   #errorCount := #errorCount + 1;\n\tEND_IF;\n";
        }

        /// <summary>An array type counted from 0.</summary>
        /// <param name="count">How many elements, at least one.</param>
        /// <param name="elementType">The element type, e.g. <c>DInt</c>.</param>
        /// <returns>E.g. <c>Array[0..3] of DInt</c>.</returns>
        internal static string WriteArrayType(int count, string elementType)
        {
            return "Array[0.." + FormatNumber(count - 1) + "] of " + elementType;
        }

        /// <summary>A number as SCL writes it, whatever the culture of the machine.</summary>
        /// <param name="value">The number.</param>
        /// <returns>Its decimal digits.</returns>
        internal static string FormatNumber(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>A port as a comment names it.</summary>
        /// <param name="port">The port; 0 is the CPU's choice.</param>
        /// <returns>The number, or <c>chosen by the CPU</c>.</returns>
        internal static string DescribePort(int port)
        {
            return port == CommunicationPorts.AnyPort ? "chosen by the CPU" : FormatNumber(port);
        }
    }
}
