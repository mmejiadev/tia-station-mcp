using TiaMcpServer.Gsd;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdAllowedValuesTests
    {
        [TestMethod]
        [DataRow("0 1 2 3", 2, true)]
        [DataRow("0 1 2 3", 4, false)]
        [DataRow("0..255", 255, true)]
        [DataRow("10..1000", 9, false)]
        [DataRow("0-255", 128, true)]
        [DataRow("1,2,5", 5, true)]
        [DataRow("1 4..6", 5, true)]
        [DataRow("-10..10", -5, true)]
        [DataRow("", 12345, true)]
        [DataRow("0x00..0x0F", 15, true)]
        public void Allows_TheFormsTheFilesUse(string allowed, long value, bool expected)
        {
            Assert.AreEqual(expected, GsdAllowedValues.Allows(allowed, value));
        }

        [TestMethod]
        public void Allows_TextThatDoesNotParse_AllowsNothing()
        {
            Assert.IsFalse(GsdAllowedValues.Allows("about five", 5));
        }
    }
}
