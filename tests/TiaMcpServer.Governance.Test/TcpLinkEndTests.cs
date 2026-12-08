using System;
using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>One end of a TCP link, and the field a refusal names: the one the caller sent.</remarks>
    [TestClass]
    public sealed class TcpLinkEndTests
    {
        [TestMethod]
        public void Passive_ARole_NamesTheRefusedFieldAsTheToolsJsonDoes()
        {
            var exception = Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Passive("192.168.0.12", 102, 1, "server"));

            StringAssert.StartsWith(exception.Message, "server.port 102", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Active_ARole_NamesTheRefusedFieldAsTheToolsJsonDoes()
        {
            var exception = Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active("192.168.0.11", 80, 1, "client"));

            StringAssert.StartsWith(exception.Message, "client.port 80", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Active_TheThreeArgumentFactory_NamesTheActiveEnd()
        {
            var exception = Assert.ThrowsException<PortalException>(() => TcpLinkEnd.Active("127.0.0.1", 0, 1));

            StringAssert.StartsWith(exception.Message, "active.address 127.0.0.1", StringComparison.Ordinal);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        public void Passive_AnEmptyRole_IsRefused(string? role)
        {
            Assert.ThrowsException<ArgumentException>(() => TcpLinkEnd.Passive("192.168.0.12", 2000, 1, role!));
        }
    }
}
