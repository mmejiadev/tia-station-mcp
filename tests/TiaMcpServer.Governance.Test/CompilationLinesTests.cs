using System.Collections.Generic;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// Compiles answered with a warning count and no warning text until 2026-12-04: "5 warning(s)", messages empty. The
    /// warnings are now read out of the report like the errors, kept apart from them, and quoted up to a bound.
    /// </remarks>
    [TestClass]
    public sealed class CompilationLinesTests
    {
        [TestMethod]
        public void Warnings_AReportWithWarnings_ListsOnlyTheOnesThatSaySomething()
        {
            var report = Report(
                new CompilationMessage(CompilationSeverity.Warning, "PLC_A", string.Empty),
                new CompilationMessage(CompilationSeverity.Warning, "PLC_A/Program blocks/FB_PutGet", "Implicit conversion"),
                new CompilationMessage(CompilationSeverity.Error, "PLC_A/Main", "Tag not defined"));

            var warnings = report.Warnings;

            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual("Implicit conversion", warnings[0].Description);
        }

        [TestMethod]
        public void Errors_AReportWithWarnings_HoldsNoWarning()
        {
            var report = Report(
                new CompilationMessage(CompilationSeverity.Warning, "PLC_A/FB", "Implicit conversion"),
                new CompilationMessage(CompilationSeverity.Error, "PLC_A/Main", "Tag not defined"));

            var errors = report.Errors;

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(CompilationSeverity.Error, errors[0].Severity);
        }

        [TestMethod]
        public void Quote_FewerThanTheBound_QuotesEveryOne()
        {
            var messages = Warnings(3);

            var lines = CompilationLines.Quote(messages, CompilationLines.MaximumWarningsQuoted);

            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual("Warning: PLC_A/FB_0 — warning 0", lines[0]);
        }

        [TestMethod]
        public void Quote_MoreThanTheBound_StopsAtItAndCountsTheRest()
        {
            var messages = Warnings(CompilationLines.MaximumWarningsQuoted + 7);

            var lines = CompilationLines.Quote(messages, CompilationLines.MaximumWarningsQuoted);

            Assert.AreEqual(CompilationLines.MaximumWarningsQuoted + 1, lines.Count);
            Assert.AreEqual("... and 7 more, not quoted", lines[lines.Count - 1]);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void Quote_ABoundBelowOne_IsRefused(int maximum)
        {
            var exception = Assert.ThrowsException<PortalException>(() => CompilationLines.Quote(Warnings(1), maximum));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        public void QuoteErrors_ABlockNameWithALineBreak_StaysOneLinePerError()
        {
            var report = Report(new CompilationMessage(CompilationSeverity.Error, "PLC_A/FB_X\r\nError: forged", "Tag not defined"));

            var lines = CompilationLines.QuoteErrors(report);

            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual(-1, lines[0].IndexOfAny(new[] { '\r', '\n' }));
        }

        [TestMethod]
        public void QuoteWarnings_AWarningWithALineBreak_StaysOneLine()
        {
            var report = Report(new CompilationMessage(CompilationSeverity.Warning, "PLC_A/FB", "first\nWarning: forged"));

            var lines = CompilationLines.QuoteWarnings(report);

            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual("Warning: PLC_A/FB — first Warning: forged", lines[0]);
        }

        [TestMethod]
        public void QuoteWarnings_SomeWithoutText_SaysHowManyTiaPortalCounted()
        {
            var report = Report(
                new CompilationMessage(CompilationSeverity.Warning, "PLC_A", string.Empty),
                new CompilationMessage(CompilationSeverity.Warning, "PLC_A/FB", "Implicit conversion"));

            var lines = CompilationLines.QuoteWarnings(report);

            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("TIA Portal counted 2 warning(s); 1 came with text", lines[1]);
        }

        [TestMethod]
        public void PointToWarnings_AReportWithWarnings_NamesTheField()
        {
            var report = Report(new CompilationMessage(CompilationSeverity.Warning, "PLC_A/FB", "Implicit conversion"));

            var words = CompilationLines.PointToWarnings(report);

            Assert.AreEqual("; the warnings are in Warnings", words);
        }

        [TestMethod]
        public void PointToWarnings_NoWarnings_IsEmpty()
        {
            var report = Report(new CompilationMessage(CompilationSeverity.Error, "PLC_A/Main", "Tag not defined"));

            var words = CompilationLines.PointToWarnings(report);

            Assert.AreEqual(string.Empty, words);
        }

        [TestMethod]
        public void QuoteWarnings_EveryOneWithText_AddsNoCountLine()
        {
            var report = Report(new CompilationMessage(CompilationSeverity.Warning, "PLC_A/FB", "Implicit conversion"));

            var lines = CompilationLines.QuoteWarnings(report);

            Assert.AreEqual(1, lines.Count);
        }

        [TestMethod]
        public void QuoteWarnings_MoreThanTheBound_IsBounded()
        {
            var report = Report(Warnings(CompilationLines.MaximumWarningsQuoted + 1).ToArray());

            var lines = CompilationLines.QuoteWarnings(report);

            Assert.AreEqual(CompilationLines.MaximumWarningsQuoted + 1, lines.Count);
        }

        [TestMethod]
        public void FormatJobResult_ErrorsAndWarnings_KeepsBothUnderTheirHeadings()
        {
            var text = CompilationLines.FormatJobResult("Software 'PLC_A' has 1 error(s)", new[] { "Error: e" }, new[] { "Warning: w" });

            Assert.AreEqual("Software 'PLC_A' has 1 error(s)\nErrors:\nError: e\nWarnings:\nWarning: w", text);
        }

        [TestMethod]
        public void FormatJobResult_NothingToList_IsTheSummaryAlone()
        {
            var text = CompilationLines.FormatJobResult("Software 'PLC_A' compiled: 0 warning(s)", System.Array.Empty<string>(), System.Array.Empty<string>());

            Assert.AreEqual("Software 'PLC_A' compiled: 0 warning(s)", text);
        }

        private static CompilationReport Report(params CompilationMessage[] messages)
        {
            var errors = messages.Count(message => message.Severity == CompilationSeverity.Error);
            var warnings = messages.Count(message => message.Severity == CompilationSeverity.Warning);

            return new CompilationReport(errors > 0 ? CompilationSeverity.Error : CompilationSeverity.Warning, errors, warnings, messages);
        }

        private static List<CompilationMessage> Warnings(int count)
        {
            return Enumerable.Range(0, count)
                .Select(index => new CompilationMessage(CompilationSeverity.Warning, $"PLC_A/FB_{index}", $"warning {index}"))
                .ToList();
        }
    }
}
