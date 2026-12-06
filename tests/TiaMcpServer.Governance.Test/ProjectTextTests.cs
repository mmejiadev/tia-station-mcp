using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// Text from a project is quoted line by line in answers a program reads. A control character in it must never become a
    /// line of its own.
    /// </remarks>
    [TestClass]
    public sealed class ProjectTextTests
    {
        [TestMethod]
        [DataRow("FB_1\r\nError: forged", "FB_1  Error: forged")]
        [DataRow("FB_1\nx", "FB_1 x")]
        [DataRow("tab\there", "tab here")]
        [DataRow("nul\0here", "nul here")]
        [DataRow("next\u0085line", "next line")]
        public void MakeOneLine_ControlCharacters_BecomeSpaces(string text, string expected)
        {
            var line = ProjectText.MakeOneLine(text);

            Assert.AreEqual(expected, line);
        }

        [TestMethod]
        [DataRow(0x2028, DisplayName = "line separator")]
        [DataRow(0x2029, DisplayName = "paragraph separator")]
        [DataRow(0x202E, DisplayName = "right-to-left override")]
        [DataRow(0x200B, DisplayName = "zero-width space")]
        [DataRow(0xFEFF, DisplayName = "byte order mark")]
        public void MakeOneLine_SeparatorsAndInvisibleFormatCharacters_BecomeSpaces(int codePoint)
        {
            var text = "FB_1" + (char)codePoint + "Error: forged";

            var line = ProjectText.MakeOneLine(text);

            Assert.AreEqual("FB_1 Error: forged", line);
        }

        [TestMethod]
        public void MakeOneLine_PlainText_IsUnchanged()
        {
            var line = ProjectText.MakeOneLine("PLC_1/Program blocks/FB_Station (FB3)");

            Assert.AreEqual("PLC_1/Program blocks/FB_Station (FB3)", line);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void MakeOneLine_NothingGiven_IsEmpty(string? text)
        {
            var line = ProjectText.MakeOneLine(text);

            Assert.AreEqual(string.Empty, line);
        }
    }
}
