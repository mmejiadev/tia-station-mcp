using System.Collections.Generic;
using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdParameterCodecTests
    {
        private static GsdParameterRecord Record()
        {
            return GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml).AccessPoints[0].ParameterRecords[0];
        }

        [TestMethod]
        public void Decode_TheRecordsBytes_GivesEachValueAndItsText()
        {
            var readings = GsdParameterCodec.Decode(Record(), new byte[] { 0x01, 0x2C, 0x83, 0x00 });

            Assert.AreEqual(3L, readings[0].Value);
            Assert.AreEqual("Automatic", readings[0].Text);
            Assert.AreEqual(1L, readings[1].Value);
            Assert.AreEqual("Yes", readings[1].Text);
            Assert.AreEqual(300L, readings[2].Value);
        }

        [TestMethod]
        public void Decode_TooFewBytes_LeavesTheValueUnknown()
        {
            var readings = GsdParameterCodec.Decode(Record(), new byte[] { 0x01 });

            Assert.IsNull(readings[2].Value);
        }

        [TestMethod]
        public void Encode_ANamedValueAndANumber_ChangeOnlyTheirBits()
        {
            var changes = new Dictionary<string, string> { ["Mode"] = "off", ["close time"] = "500" };

            var bytes = GsdParameterCodec.Encode(Record(), new byte[] { 0x01, 0x2C, 0x83, 0x5A }, changes);

            CollectionAssert.AreEqual(new byte[] { 0x01, 0xF4, 0x80, 0x5A }, bytes);
        }

        [TestMethod]
        public void Encode_AValueOutsideTheAllowedOnes_ThrowsInvalidParams()
        {
            var changes = new Dictionary<string, string> { ["Close time"] = "5" };

            var failure = Assert.ThrowsException<PortalException>(() => GsdParameterCodec.Encode(Record(), new byte[4], changes));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
            StringAssert.Contains(failure.Message, "10..1000", System.StringComparison.Ordinal);
        }

        [TestMethod]
        public void Encode_AValueTooWideForItsBits_ThrowsInvalidParams()
        {
            var record = ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus).AccessPoints[0].ParameterRecords[0];

            var failure = Assert.ThrowsException<PortalException>(() => GsdParameterCodec.Encode(record, new byte[4], new Dictionary<string, string> { ["Diagnosis"] = "2" }));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        [TestMethod]
        public void Encode_AFixedParameter_ThrowsInvalidState()
        {
            var failure = Assert.ThrowsException<PortalException>(() => GsdParameterCodec.Encode(Record(), new byte[4], new Dictionary<string, string> { ["Reserved"] = "1" }));

            Assert.AreEqual(PortalErrorCode.InvalidState, failure.Code);
        }

        [TestMethod]
        public void Encode_AnUnknownParameter_NamesTheOnesThereAre()
        {
            var failure = Assert.ThrowsException<PortalException>(() => GsdParameterCodec.Encode(Record(), new byte[4], new Dictionary<string, string> { ["Speed"] = "1" }));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
            StringAssert.Contains(failure.Message, "Close time", System.StringComparison.Ordinal);
        }

        [TestMethod]
        public void Encode_ThenDecode_GivesBackTheValue()
        {
            var bytes = GsdParameterCodec.Encode(Record(), new byte[4], new Dictionary<string, string> { ["Enable"] = "Yes", ["Mode"] = "2" });

            var readings = GsdParameterCodec.Decode(Record(), bytes);

            Assert.AreEqual((1L, 2L), (readings[1].Value!.Value, readings[0].Value!.Value));
            Assert.AreEqual(4, bytes.Length);
        }
    }
}
