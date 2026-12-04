using System.Linq;
using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdmlReaderTests
    {
        [TestMethod]
        public void Read_AGsdml_GivesTheVendorAndTheDevice()
        {
            var description = GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml);

            Assert.AreEqual("Acme Automation", description.Source.Vendor.Name);
            Assert.AreEqual("0x0ABC", description.Source.Vendor.Id);
            Assert.AreEqual("I/O - Gripper", description.Source.Device.Family);
            Assert.AreEqual("Electric gripper, Größe 2", description.Source.Device.Description);
            Assert.AreEqual(GsdProtocol.Profinet, description.Source.Protocol);
        }

        /// <remarks>The identifier form measured on TIA Portal V21 with the Universal Robots GSDML, 2026-12-04.</remarks>
        [TestMethod]
        public void Read_AGsdml_BuildsTheCatalogueTypeIdentifiers()
        {
            var description = GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml);

            Assert.AreEqual("GSD:GSDML-V2.31-ACME-GRIPPER-20240115.XML/DAP/DAP 1", description.AccessPoints.Single().Identity.TypeIdentifier);
            Assert.AreEqual("GSD:GSDML-V2.31-ACME-GRIPPER-20240115.XML/M/M_State", description.Modules[0].Identity.TypeIdentifier);
        }

        [TestMethod]
        public void Read_AModule_AddsUpItsInputAndOutputBytes()
        {
            var module = GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml).Modules[0];

            Assert.AreEqual("State 10 bytes", module.Identity.Name);
            Assert.AreEqual("ACM-STATE", module.Identity.OrderNumber);
            Assert.AreEqual(10, module.InputBytes);
            Assert.AreEqual(4, module.OutputBytes);
        }

        [TestMethod]
        public void Read_ADataTypeOfUnknownSize_LeavesTheSizeUnknown()
        {
            var module = GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml).Modules[1];

            Assert.IsNull(module.InputBytes);
            Assert.AreEqual(0, module.OutputBytes);
        }

        [TestMethod]
        public void Read_AParameterRecord_NamesEachParameterAndItsChoices()
        {
            var record = GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml).AccessPoints[0].ParameterRecords.Single();
            var mode = record.Parameters[0];

            Assert.AreEqual(130, record.Index);
            Assert.AreEqual(4, record.Length);
            Assert.AreEqual("Mode", mode.Name);
            Assert.AreEqual(2, mode.Position.BitLength);
            Assert.AreEqual("Automatic", mode.Values.Choices.Single(choice => choice.Key == "3").Value);
            Assert.IsFalse(record.Parameters[3].Values.IsChangeable);
        }

        [TestMethod]
        public void Read_XmlWithoutADeviceIdentity_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => GsdmlReader.Read(GsdSamples.GsdmlFileName, "<a><b/></a>"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        /// <remarks>A GSDML file is untrusted: a DTD could expand entities without end or read another file.</remarks>
        [TestMethod]
        public void Read_ADocumentType_IsRefused()
        {
            const string hostile = @"<?xml version=""1.0""?><!DOCTYPE a [<!ENTITY x SYSTEM ""file:///c:/windows/win.ini"">]><a>&x;</a>";

            var failure = Assert.ThrowsException<PortalException>(() => GsdmlReader.Read(GsdSamples.GsdmlFileName, hostile));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }
    }
}
