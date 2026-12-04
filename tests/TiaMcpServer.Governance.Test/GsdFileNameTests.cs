using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdFileNameTests
    {
        [TestMethod]
        [DataRow("GSDML-V2.31-UR-UR-20160505.xml", GsdProtocol.Profinet)]
        [DataRow("gsdml-v2.1-abb-robotics-pnsw-device-20111221.xml", GsdProtocol.Profinet)]
        [DataRow("GSDML-V2.43-Vendor-Device-20240115-101500.xml", GsdProtocol.Profinet)]
        [DataRow("SIEM8139.GSD", GsdProtocol.Profibus)]
        [DataRow("siem8139.gse", GsdProtocol.Profibus)]
        public void ProtocolOf_DeviceDescriptionNames_AreRecognised(string name, GsdProtocol protocol)
        {
            Assert.AreEqual(protocol, GsdFileName.ProtocolOf(name));
        }

        [TestMethod]
        [DataRow("readme.xml")]
        [DataRow("GSDML-V2.31-UR-UR.xml")]
        [DataRow("device.gsdx")]
        [DataRow("")]
        public void ProtocolOf_OtherNames_AreNeither(string name)
        {
            Assert.IsNull(GsdFileName.ProtocolOf(name));
        }

        [TestMethod]
        public void Require_ANameThatIsNeither_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => GsdFileName.Require(@"C:\x\robot.xml"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        /// <remarks>Both measured on TIA Portal V21, 2026-12-04.</remarks>
        [TestMethod]
        public void CatalogKeyAndFolder_FollowWhatTiaPortalDoes()
        {
            const string name = "GSDML-V2.31-UR-UR-20160505.xml";

            Assert.AreEqual("GSD:GSDML-V2.31-UR-UR-20160505.XML", GsdFileName.CatalogKey(name));
            Assert.AreEqual("gsdml-v2.31-ur-ur-20160505", GsdFileName.InstalledFolderName(name));
        }

        [TestMethod]
        [DataRow("GSDML-V2.31-UR-UR-20160505.xml", "20160505")]
        [DataRow("GSDML-V2.43-Vendor-Device-20240115-101500.xml", "20240115-101500")]
        [DataRow("SIEM8139.GSD", "")]
        public void VersionStamp_IsTheDateInTheName(string name, string stamp)
        {
            Assert.AreEqual(stamp, GsdFileName.VersionStamp(name));
        }
    }
}
