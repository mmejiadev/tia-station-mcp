using System.Linq;
using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class ProfibusGsdReaderTests
    {
        [TestMethod]
        public void Read_AGsd_GivesTheVendorTheSlaveAndItsContinuedName()
        {
            var description = ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus);
            var slave = description.AccessPoints.Single();

            Assert.AreEqual("ACME GmbH", description.Source.Vendor.Name);
            Assert.AreEqual("0x0815", description.Source.Device.Id);
            Assert.AreEqual("Valve island VI-16", slave.Identity.Name);
            Assert.AreEqual("ACM-VI16", slave.Identity.OrderNumber);
            Assert.AreEqual(GsdProtocol.Profibus, description.Source.Protocol);
        }

        [TestMethod]
        public void Read_Modules_DecodeTheirInputAndOutputSizes()
        {
            var modules = ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus).Modules;

            Assert.AreEqual(3, modules.Count);
            Assert.AreEqual((0, 2), (modules[0].InputBytes, modules[0].OutputBytes));
            Assert.AreEqual((2, 0), (modules[1].InputBytes, modules[1].OutputBytes));
            Assert.AreEqual((32, 32), (modules[2].InputBytes, modules[2].OutputBytes));
            Assert.AreEqual("2", modules[1].Identity.Id);
        }

        [TestMethod]
        public void Read_TheSlavesParameters_AreOneRecordWithTextsAndBitPositions()
        {
            var record = ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus).AccessPoints[0].ParameterRecords.Single();
            var diagnosis = record.Parameters[0];

            Assert.AreEqual(4, record.Length);
            Assert.AreEqual("Diagnosis", diagnosis.Name);
            Assert.AreEqual((0, 2, 1), (diagnosis.Position.ByteOffset, diagnosis.Position.BitOffset, diagnosis.Position.BitLength));
            Assert.AreEqual("On; really", diagnosis.Values.Choices.Single(choice => choice.Key == "1").Value);
            Assert.AreEqual("1-10", record.Parameters[1].Values.AllowedValues);
        }

        [TestMethod]
        public void Read_AModulesOwnParameters_AreItsRecord()
        {
            var module = ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus).Modules[1];

            Assert.AreEqual("Filter time", module.ParameterRecords.Single().Parameters.Single().Name);
            Assert.AreEqual(1, module.ParameterRecords[0].Length);
        }

        [TestMethod]
        public void Read_TextWithoutAVendor_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => ProfibusGsdReader.Read("X.GSD", "Model_Name = \"x\""));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }
    }
}
