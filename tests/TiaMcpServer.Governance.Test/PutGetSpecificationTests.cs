using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>What a PUT or GET job must be before any SCL is written for it.</remarks>
    [TestClass]
    public sealed class PutGetSpecificationTests
    {
        [TestMethod]
        [DataRow("16#0000")]
        [DataRow("16#1000")]
        [DataRow("100", DisplayName = "the digits TIA Portal shows, without their base")]
        [DataRow("256")]
        [DataRow(null)]
        public void Create_AConnectionIdWithoutBaseOrOutOfRange_IsRefused(string? connectionId)
        {
            Assert.ThrowsException<PortalException>(() => PutGetSpecification.Create("Lab", connectionId, PutGetArea.Create(PutGetOperation.Put, 31, 4)));
        }

        [TestMethod]
        public void Create_MissingArea_IsRefused()
        {
            Assert.ThrowsException<PortalException>(() => PutGetSpecification.Create("Lab", "16#0100", null));
        }

        [TestMethod]
        public void Create_TheIdGetPlcConnectionsShows_GivesTheLiteralPutAndGetNeed()
        {
            var job = PutGetSpecification.Create("Lab", "16#0100", PutGetArea.Create(PutGetOperation.Put, 31, 4));

            Assert.AreEqual("W#16#0100", job.ConnectionId.SclLiteral);
        }
    }
}
