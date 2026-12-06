using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The rules a TCP link is held to before any SCL is written, from the V21 help ("Assignment of port numbers", TCON's
    /// ID range, TSEND_C's 8192 bytes) and from the link measured in PLCSIM Advanced on 2026-12-04 and 2026-12-06.
    /// </remarks>
    [TestClass]
    public sealed class TcpLinkSpecificationTests
    {
        [TestMethod]
        public void Create_TheMeasuredLink_IsAccepted()
        {
            var link = TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 5), TcpLinkEnd.Passive("192.168.0.12", 2100, 6), 4);

            Assert.AreEqual("Lab", link.Name.Value);
            Assert.AreEqual(2100, link.Passive.LocalPort);
            Assert.AreEqual(5, link.Active.ConnectionId.Value);
        }

        [TestMethod]
        public void Create_BothEndsOneAddress_IsRefused()
        {
            var exception = Assert.ThrowsException<PortalException>(() =>
                TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 1), TcpLinkEnd.Passive("192.168.0.11", 2000, 1), 4));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        public void Create_AMissingEnd_IsRefused()
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkSpecification.Create("Lab", null, TcpLinkEnd.Passive("192.168.0.12", 2000, 1), 4));
            Assert.ThrowsException<PortalException>(() => TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 1), null, 4));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        [DataRow(TcpLinkSpecification.MaximumValues + 1)]
        public void Create_ValuesOutOfRange_IsRefused(int values)
        {
            Assert.ThrowsException<PortalException>(() =>
                TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 1), TcpLinkEnd.Passive("192.168.0.12", 2000, 1), values));
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(TcpLinkSpecification.MaximumValues)]
        public void Create_ValuesAtTheLimits_IsAccepted(int values)
        {
            var link = TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 1), TcpLinkEnd.Passive("192.168.0.12", 2000, 1), values);

            Assert.AreEqual(values, link.Values);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(CommunicationPorts.MaximumProgrammedPort)]
        public void Active_LocalPortZeroOrInRange_IsAccepted(int port)
        {
            var end = TcpLinkEnd.Active("192.168.0.11", port, 1);

            Assert.AreEqual(port, end.LocalPort);
        }

        [TestMethod]
        [DataRow(-1)]
        [DataRow(CommunicationPorts.MaximumProgrammedPort + 1)]
        [DataRow(65535)]
        public void Active_LocalPortOutOfRange_IsRefused(int port)
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active("192.168.0.11", port, 1));
        }

        [TestMethod]
        [DataRow(0, DisplayName = "a passive end must name the port it listens on")]
        [DataRow(CommunicationPorts.MaximumProgrammedPort + 1)]
        public void Passive_PortZeroOrOutOfRange_IsRefused(int port)
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Passive("192.168.0.12", port, 1));
        }

        /// <remarks>Each measured 2026-12-06 in PLCSIM Advanced: TRCV_C on these ports failed every call with 16#80A2.</remarks>
        [TestMethod]
        [DataRow(80)]
        [DataRow(102)]
        [DataRow(161)]
        [DataRow(443)]
        [DataRow(34962)]
        [DataRow(34963)]
        [DataRow(34964)]
        public void Ends_APortTheCpuKeepsForItself_IsRefused(int port)
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Passive("192.168.0.12", port, 1));
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active("192.168.0.11", port, 1));
        }

        /// <remarks>Measured listening without error in the same run as the refused ones.</remarks>
        [TestMethod]
        [DataRow(20)]
        [DataRow(123)]
        [DataRow(502)]
        [DataRow(2000)]
        [DataRow(4840)]
        public void Passive_APortMeasuredFree_IsAccepted(int port)
        {
            var end = TcpLinkEnd.Passive("192.168.0.12", port, 1);

            Assert.AreEqual(port, end.LocalPort);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(PlcConnectionId.Maximum + 1)]
        public void Ends_ConnectionIdOutOfRange_IsRefused(int connectionId)
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active("192.168.0.11", 0, connectionId));
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Passive("192.168.0.12", 2000, connectionId));
        }

        [TestMethod]
        [DataRow("0.0.0.0")]
        [DataRow("127.0.0.1")]
        [DataRow("224.0.0.5")]
        [DataRow("255.255.255.255")]
        public void Ends_AnAddressNoPlcCanHold_IsRefused(string address)
        {
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active(address, 0, 1));
            Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Passive(address, 2000, 1));
        }
    }
}
