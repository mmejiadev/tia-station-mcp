using TiaMcpServer.Gsd;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class ProfibusConfigBytesTests
    {
        [TestMethod]
        [DataRow("0x10", 1, 0)]
        [DataRow("0x20", 0, 1)]
        [DataRow("0x31", 2, 2)]
        [DataRow("0x50", 2, 0)]
        [DataRow("0x13,0x23", 4, 4)]
        [DataRow("0x41,0x40,0x00", 2, 0)]
        [DataRow("0x81,0x03,0x00", 0, 4)]
        [DataRow("0xC1,0x1F,0x1F,0x00", 32, 32)]
        public void Decode_IdentifierBytes_GiveTheSizes(string bytes, int input, int output)
        {
            var sizes = ProfibusConfigBytes.Decode(bytes);

            Assert.AreEqual((input, output), (sizes.Input, sizes.Output));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("0xZZ")]
        [DataRow("0x41")]
        [DataRow("0xC1,0x1F")]
        [DataRow("300")]
        public void Decode_BytesThatDoNotDecode_GiveNoSize(string bytes)
        {
            var sizes = ProfibusConfigBytes.Decode(bytes);

            Assert.IsNull(sizes.Input);
            Assert.IsNull(sizes.Output);
        }
    }
}
