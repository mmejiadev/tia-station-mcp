using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>Addresses that end in generated SCL: four decimal numbers, and only what one PLC can hold where it matters.</remarks>
    [TestClass]
    public sealed class Ipv4AddressTests
    {
        [TestMethod]
        public void Parse_DottedDecimal_ReadsEachOctetInPlace()
        {
            var address = Ipv4Address.Parse("192.168.0.12", "address");

            Assert.AreEqual(192, address.GetOctet(1));
            Assert.AreEqual(168, address.GetOctet(2));
            Assert.AreEqual(0, address.GetOctet(3));
            Assert.AreEqual(12, address.GetOctet(4));
            Assert.AreEqual("192.168.0.12", address.ToString());
        }

        [TestMethod]
        [DataRow("192.168.0")]
        [DataRow("192.168.0.1.5")]
        [DataRow("192.168.0.256")]
        [DataRow("0x7F.0.0.1")]
        [DataRow("192.168.0.-1")]
        [DataRow("192.168. 0.1")]
        [DataRow("192.168.0.1;")]
        [DataRow("192.168.010.12", DisplayName = "a leading zero, octal to many tools")]
        [DataRow("192.168.0.00")]
        [DataRow("")]
        [DataRow(null)]
        public void Parse_NotFourDecimalOctets_IsRefused(string? text)
        {
            var exception = Assert.ThrowsException<PortalException>(() => Ipv4Address.Parse(text, "address"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        [DataRow("192.168.0.11", true)]
        [DataRow("10.0.0.255", true, DisplayName = "an ordinary host under a /16 mask")]
        [DataRow("0.0.0.0", false)]
        [DataRow("0.1.2.3", false, DisplayName = "anywhere in this network, 0.x.x.x")]
        [DataRow("1.0.0.0", true)]
        [DataRow("126.255.255.255", true)]
        [DataRow("128.0.0.0", true)]
        [DataRow("223.255.255.255", true)]
        [DataRow("127.0.0.1", false)]
        [DataRow("127.255.0.9", false)]
        [DataRow("224.0.0.1", false)]
        [DataRow("239.1.2.3", false)]
        [DataRow("255.255.255.255", false)]
        public void IsUnicastHost_Address_SaysWhetherOnePlcCanHoldIt(string text, bool expected)
        {
            var address = Ipv4Address.Parse(text, "address");

            Assert.AreEqual(expected, address.IsUnicastHost);
        }

        [TestMethod]
        public void Parse_ARefusedAddressWithALineBreak_IsQuotedOnOneLine()
        {
            var exception = Assert.ThrowsException<PortalException>(() => Ipv4Address.Parse("1.2.3.4\nError: forged", "address"));

            Assert.AreEqual(-1, exception.Message.IndexOf('\n'));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(5)]
        public void GetOctet_PositionOutsideOneToFour_IsRefused(int position)
        {
            var address = Ipv4Address.Parse("192.168.0.1", "address");

            var exception = Assert.ThrowsException<PortalException>(() => address.GetOctet(position));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }
    }
}
