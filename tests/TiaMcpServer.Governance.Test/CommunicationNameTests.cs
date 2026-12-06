using System;
using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The name ends inside generated SCL between quotes. Nothing that could close a quote, start a comment or end a line
    /// may get through, and a refused name is not echoed back.
    /// </remarks>
    [TestClass]
    public sealed class CommunicationNameTests
    {
        [TestMethod]
        [DataRow("Line1")]
        [DataRow("Press_To_Robot")]
        [DataRow("a")]
        public void Parse_LettersDigitsUnderscores_IsAccepted(string text)
        {
            var name = CommunicationName.Parse(text, "name");

            Assert.AreEqual(text, name.Value);
        }

        [TestMethod]
        [DataRow("Lab\"; END_FUNCTION_BLOCK", DisplayName = "a quote that closes the block name")]
        [DataRow("Lab\"x", DisplayName = "a quote alone")]
        [DataRow("Lab'x", DisplayName = "a single quote")]
        [DataRow("Lab;x", DisplayName = "a semicolon alone")]
        [DataRow("Lab//x", DisplayName = "a comment")]
        [DataRow("Lab(*x*)", DisplayName = "a block comment")]
        [DataRow("Lab\nx", DisplayName = "a line break")]
        [DataRow("Lab x", DisplayName = "a space")]
        [DataRow("1Lab", DisplayName = "a digit first")]
        [DataRow("_Lab", DisplayName = "an underscore first")]
        [DataRow("Lаb", DisplayName = "a Cyrillic letter that looks Latin")]
        [DataRow("Estación", DisplayName = "a letter outside ASCII")]
        [DataRow("", DisplayName = "empty")]
        [DataRow(null, DisplayName = "missing")]
        public void Parse_AnythingElse_IsRefused(string? text)
        {
            var exception = Assert.ThrowsException<PortalException>(() => CommunicationName.Parse(text, "name"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        public void Parse_LongerThanTheLimit_IsRefused()
        {
            var text = new string('A', CommunicationName.MaximumLength + 1);

            Assert.ThrowsException<PortalException>(() => CommunicationName.Parse(text, "name"));
        }

        [TestMethod]
        public void Parse_ARefusedName_IsNotEchoed()
        {
            var exception = Assert.ThrowsException<PortalException>(() => CommunicationName.Parse("Lab\"; END_FUNCTION_BLOCK", "name"));

            Assert.AreEqual(-1, exception.Message.IndexOf("END_FUNCTION_BLOCK", StringComparison.Ordinal));
        }
    }
}
