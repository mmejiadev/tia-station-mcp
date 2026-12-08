using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>What a Modbus TCP link must be before any SCL is written for it.</remarks>
    [TestClass]
    public sealed class ModbusLinkSpecificationTests
    {
        [TestMethod]
        public void Create_ClientAndServerOneAddress_IsRefused()
        {
            Assert.ThrowsException<PortalException>(() => ModbusLinkSpecification.Create(
                "Lab",
                TcpLinkEnd.Active("192.168.0.11", 0, 1, "client"),
                TcpLinkEnd.Passive("192.168.0.11", 502, 2, "server"),
                ModbusRegisters.Create(ModbusDirection.Read, 0, 1)));
        }

        [TestMethod]
        public void Create_MissingRegisters_IsRefused()
        {
            Assert.ThrowsException<PortalException>(() => ModbusLinkSpecification.Create(
                "Lab",
                TcpLinkEnd.Active("192.168.0.11", 0, 1, "client"),
                TcpLinkEnd.Passive("192.168.0.12", 502, 2, "server"),
                null));
        }

        [TestMethod]
        public void Create_AName_CannotCarrySclIntoTheSource()
        {
            Assert.ThrowsException<PortalException>(() => ModbusLinkSpecification.Create(
                "Lab\"; END_FUNCTION_BLOCK",
                TcpLinkEnd.Active("192.168.0.11", 0, 1, "client"),
                TcpLinkEnd.Passive("192.168.0.12", 502, 2, "server"),
                ModbusRegisters.Create(ModbusDirection.Read, 0, 1)));
        }
    }
}
