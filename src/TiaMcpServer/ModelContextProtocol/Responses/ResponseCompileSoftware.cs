using System.Collections.Generic;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>Result of compiling a PLC software.</summary>
    public sealed class ResponseCompileSoftware : ResponseMessage
    {
        /// <summary>Creates the response.</summary>
        /// <param name="errorCount">Errors reported by the compiler.</param>
        /// <param name="warningCount">Warnings reported by the compiler.</param>
        /// <param name="messages">Every error message, one readable line each.</param>
        /// <param name="warnings">The warning messages, one readable line each, bounded in number.</param>
        public ResponseCompileSoftware(int errorCount, int warningCount, IReadOnlyList<string> messages, IReadOnlyList<string> warnings)
        {
            ErrorCount = errorCount;
            WarningCount = warningCount;
            Messages = messages;
            Warnings = warnings;
        }

        /// <summary>Errors reported by the compiler.</summary>
        public int ErrorCount { get; }

        /// <summary>Warnings reported by the compiler.</summary>
        public int WarningCount { get; }

        /// <summary>
        /// Every error message as <c>Severity: path — description</c>. This is what a generate, compile and fix loop reads
        /// to know what to change, which is why warnings are not in it.
        /// </summary>
        public IReadOnlyList<string> Messages { get; }

        /// <summary>
        /// The warnings, written the same way and kept apart from <see cref="Messages"/>: they do not stop the build, but
        /// some say the program will not do what it seems to.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>The message, then the errors and the warnings: a job keeps text only, and the count alone says nothing.</summary>
        /// <returns>The whole answer as text.</returns>
        public override string DescribeAsJobResult()
        {
            return CompilationLines.FormatJobResult(Message, Messages, Warnings);
        }
    }
}
