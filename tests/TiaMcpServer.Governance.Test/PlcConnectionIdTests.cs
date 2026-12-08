using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The connection ID Openness gives is hexadecimal with no prefix. Measured 2026-12-04 in PLCSIM Advanced: PUT and GET
    /// with <c>ID := 100</c> failed with STATUS 1 on every call, and worked with <c>ID := W#16#0100</c>; ten connections in
    /// a row read 100 to 109 and then 10A. These tests hold the reading to that fact, and hold it strict.
    /// </remarks>
    [TestClass]
    public sealed class PlcConnectionIdTests
    {
        [TestMethod]
        public void TryParseOpenness_OneHundred_IsTwoHundredFiftySix()
        {
            var isRead = PlcConnectionId.TryParseOpenness("100", out var id);

            Assert.IsTrue(isRead);
            Assert.AreEqual(256, id!.Value);
        }

        [TestMethod]
        [DataRow("10A", 0x010A)]
        [DataRow("10a", 0x010A)]
        [DataRow("1", 0x0001)]
        [DataRow("FFF", 0x0FFF)]
        [DataRow("0FFF", 0x0FFF)]
        public void TryParseOpenness_HexadecimalInRange_ReadsIt(string text, int expected)
        {
            var isRead = PlcConnectionId.TryParseOpenness(text, out var id);

            Assert.IsTrue(isRead);
            Assert.AreEqual(expected, id!.Value);
        }

        [TestMethod]
        public void SclLiteral_OneHundred_IsTheWordLiteral()
        {
            var id = Read("100");

            Assert.AreEqual("W#16#0100", id.SclLiteral);
            Assert.AreEqual("16#0100", id.Hexadecimal);
        }

        [TestMethod]
        public void ToString_AnyId_NeverOmitsTheBase()
        {
            var id = Read("10A");

            Assert.AreEqual("16#010A (W#16#010A in SCL)", id.ToString());
        }

        [TestMethod]
        [DataRow("0", DisplayName = "zero is below the range")]
        [DataRow("1000", DisplayName = "16#1000 is above W#16#0FFF")]
        [DataRow("FFFF", DisplayName = "a WORD, but no instruction takes it")]
        [DataRow("10000", DisplayName = "five digits")]
        [DataRow("", DisplayName = "empty")]
        [DataRow(" 100", DisplayName = "leading white space")]
        [DataRow("100 ", DisplayName = "trailing white space")]
        [DataRow("+100", DisplayName = "a sign")]
        [DataRow("-1", DisplayName = "a negative number")]
        [DataRow("16#100", DisplayName = "a prefix Openness does not write")]
        [DataRow("0x100", DisplayName = "a C prefix")]
        [DataRow("1G0", DisplayName = "not a hexadecimal digit")]
        [DataRow("１００", DisplayName = "full-width digits")]
        [DataRow("10\n0", DisplayName = "a line break")]
        public void TryParseOpenness_NotAnIdAnInstructionTakes_IsRefused(string text)
        {
            var isRead = PlcConnectionId.TryParseOpenness(text, out var id);

            Assert.IsFalse(isRead);
            Assert.IsNull(id);
        }

        [TestMethod]
        public void TryParseOpenness_Null_IsRefused()
        {
            var isRead = PlcConnectionId.TryParseOpenness(null, out var id);

            Assert.IsFalse(isRead);
            Assert.IsNull(id);
        }

        private static PlcConnectionId Read(string text)
        {
            Assert.IsTrue(PlcConnectionId.TryParseOpenness(text, out var id), $"'{text}' was not read");
            return id!;
        }

        [TestMethod]
        [DataRow("16#0100", 256)]
        [DataRow("W#16#0100", 256)]
        [DataRow("16#10A", 266)]
        [DataRow("W#16#0FFF", PlcConnectionId.Maximum)]
        [DataRow("16#1", 1)]
        public void ParseWithBase_AnIdWithItsBase_ReadsIt(string text, int expected)
        {
            Assert.AreEqual(expected, PlcConnectionId.ParseWithBase(text, "connectionId").Value);
        }

        /// <remarks>A bare 100 is what TIA Portal shows for 16#0100; read as decimal it gives 16#0064 and STATUS 1 on every job.</remarks>
        [TestMethod]
        [DataRow("100")]
        [DataRow("256")]
        [DataRow("0x0100")]
        [DataRow("16#")]
        [DataRow("16#00100")]
        [DataRow("w#16#0100")]
        [DataRow(" 16#0100")]
        [DataRow("16#0000")]
        [DataRow("W#16#1000")]
        [DataRow("")]
        [DataRow(null)]
        public void ParseWithBase_WithoutItsBaseOrOutOfRange_IsRefused(string? text)
        {
            var exception = Assert.ThrowsException<PortalException>(() => PlcConnectionId.ParseWithBase(text, "connectionId"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        public void ParseWithBase_ARefusal_DoesNotEchoTheText()
        {
            var exception = Assert.ThrowsException<PortalException>(() => PlcConnectionId.ParseWithBase("16#zz forged", "connectionId"));

            Assert.AreEqual(-1, exception.Message.IndexOf("forged", System.StringComparison.Ordinal));
        }
    }
}
