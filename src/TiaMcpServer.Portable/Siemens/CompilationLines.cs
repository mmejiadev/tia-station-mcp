using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TiaMcpServer.Siemens
{
    /// <summary>Writes compiler messages as the readable lines a compile answers with.</summary>
    /// <remarks>
    /// Paths and descriptions name blocks and quote comments from the project, so every line goes through
    /// <see cref="ProjectText.MakeOneLine"/>: a block name holding a line break must not add an "Error:" line of its own to
    /// what a fix loop reads.
    /// </remarks>
    public static class CompilationLines
    {
        /// <summary>
        /// The most warnings one answer quotes. A project that has never been tidied can carry hundreds, and an answer that
        /// quoted them all would bury the errors beside them; the count says how many were left out.
        /// </summary>
        public const int MaximumWarningsQuoted = 50;

        /// <summary>The words that send the reader of a compile's message to its warnings, when it has any.</summary>
        /// <param name="report">The report.</param>
        /// <returns><c>; the warnings are in Warnings</c>, or empty when there are none.</returns>
        /// <remarks>
        /// The warnings left Messages for a field of their own on 2026-12-04; a message that still pointed only at Messages
        /// sent the reader where the warnings no longer are.
        /// </remarks>
        /// <exception cref="ArgumentNullException">When <paramref name="report"/> is null.</exception>
        public static string PointToWarnings(CompilationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            return report.WarningCount > 0 ? "; the warnings are in Warnings" : string.Empty;
        }

        /// <summary>Every error of a report, one line each. Not bounded: each is something that must be fixed.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The lines, in the compiler's order.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="report"/> is null.</exception>
        public static IReadOnlyList<string> QuoteErrors(CompilationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            return report.Errors.Select(FormatLine).ToList();
        }

        /// <summary>The warnings of a report, one line each, at most <see cref="MaximumWarningsQuoted"/>.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The lines, and a last one counting those left out.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="report"/> is null.</exception>
        public static IReadOnlyList<string> QuoteWarnings(CompilationReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            var lines = new List<string>(Quote(report.Warnings, MaximumWarningsQuoted));

            // TIA Portal's count and the warnings that carry text can differ; saying so keeps the two numbers from contradicting each other unexplained.
            if (report.WarningCount > report.Warnings.Count)
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "TIA Portal counted {0} warning(s); {1} came with text",
                    report.WarningCount,
                    report.Warnings.Count));
            }

            return lines;
        }

        /// <summary>Writes messages as lines, at most <paramref name="maximum"/> of them and a last one saying how many were left out.</summary>
        /// <param name="messages">The messages, in the compiler's order.</param>
        /// <param name="maximum">How many to quote; at least one.</param>
        /// <returns>One line per message quoted.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="messages"/> is null.</exception>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when <paramref name="maximum"/> is below one.</exception>
        public static IReadOnlyList<string> Quote(IReadOnlyList<CompilationMessage> messages, int maximum)
        {
            if (messages == null)
            {
                throw new ArgumentNullException(nameof(messages));
            }

            if (maximum < 1)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"At least one message must be quoted, not {maximum}");
            }

            var lines = messages.Take(maximum).Select(FormatLine).ToList();

            if (messages.Count > maximum)
            {
                lines.Add(string.Format(CultureInfo.InvariantCulture, "... and {0} more, not quoted", messages.Count - maximum));
            }

            return lines;
        }

        /// <summary>Writes a compile's whole answer as the one text a background job keeps.</summary>
        /// <param name="summary">The answer's message, e.g. <c>Software 'PLC_1' compiled: 2 warning(s)</c>.</param>
        /// <param name="errors">The error lines.</param>
        /// <param name="warnings">The warning lines.</param>
        /// <returns>The summary, then the errors and the warnings, each under its heading and only when there are any.</returns>
        /// <remarks>
        /// A job keeps text and nothing else, so a compile run as a job lost its error and warning lists and answered with
        /// a count alone - the fault this class was written for, by another road.
        /// </remarks>
        /// <exception cref="ArgumentNullException">When <paramref name="errors"/> or <paramref name="warnings"/> is null.</exception>
        public static string FormatJobResult(string? summary, IReadOnlyList<string> errors, IReadOnlyList<string> warnings)
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }

            if (warnings == null)
            {
                throw new ArgumentNullException(nameof(warnings));
            }

            var text = new StringBuilder(summary ?? string.Empty);
            AppendSection(text, "Errors:", errors);
            AppendSection(text, "Warnings:", warnings);

            return text.ToString();
        }

        private static void AppendSection(StringBuilder text, string heading, IReadOnlyList<string> lines)
        {
            if (lines.Count == 0)
            {
                return;
            }

            text.Append('\n').Append(heading);

            foreach (var line in lines)
            {
                text.Append('\n').Append(line);
            }
        }

        private static string FormatLine(CompilationMessage message)
        {
            return ProjectText.MakeOneLine(message.ToString());
        }
    }
}
