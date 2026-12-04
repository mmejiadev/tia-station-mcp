using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdDescriptionWriterTests
    {
        private static GsdFound Gripper()
        {
            return new GsdFound(System.IO.Path.Combine(System.IO.Path.GetTempPath(), GsdSamples.GsdmlFileName), false, GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdSamples.Gsdml));
        }

        private static GsdFound ProfibusSlave()
        {
            return new GsdFound(System.IO.Path.Combine(System.IO.Path.GetTempPath(), GsdSamples.ProfibusFileName), false, ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus));
        }

        [TestMethod]
        public void Summary_AGsdml_GivesTheTypeIdentifierAddDeviceTakes()
        {
            var summary = GsdDescriptionWriter.Summary(Gripper(), GsdInstallState.Installed);

            Assert.AreEqual("GSD:GSDML-V2.31-ACME-GRIPPER-20240115.XML/DAP/DAP 1", summary["headModules"]![0]!["typeIdentifier"]!.GetValue<string>());
            Assert.AreEqual("Installed", summary["installState"]!.GetValue<string>());
        }

        [TestMethod]
        public void Detail_AGsdml_ListsModulesWithoutParameters()
        {
            var detail = GsdDescriptionWriter.Detail(Gripper(), GsdInstallState.NotInstalled);

            var state = detail["modules"]![0]!;
            Assert.AreEqual("M_State", state["id"]!.GetValue<string>());
            Assert.AreEqual(10, state["inputBytes"]!.GetValue<int>());
            Assert.IsNull(state["parameterRecords"]);
        }

        [TestMethod]
        public void Item_TheHeadModule_GivesEachParameterWithItsNamedValues()
        {
            var item = GsdDescriptionWriter.Item(Gripper(), "DAP 1");

            var record = item["parameterRecords"]![0]!;
            var mode = record["parameters"]![0]!;
            Assert.AreEqual(130, record["index"]!.GetValue<int>());
            Assert.AreEqual(2, mode["byteOffset"]!.GetValue<int>());
            Assert.AreEqual(2, mode["bitLength"]!.GetValue<int>());
            Assert.AreEqual(2, mode["choices"]!.AsObject().Count);
        }

        [TestMethod]
        public void Item_AnIdTheFileDoesNotHave_ThrowsNotFound()
        {
            var failure = Assert.ThrowsException<PortalException>(() => GsdDescriptionWriter.Item(Gripper(), "DAP 9"));

            Assert.AreEqual(PortalErrorCode.NotFound, failure.Code);
        }

        /// <remarks>The PROFIBUS catalogue identifier is not measured, so the answer must say where to get it instead of inventing one.</remarks>
        [TestMethod]
        public void Detail_AProfibusGsd_SaysTheTypeIdentifierComesFromTheCatalogue()
        {
            var detail = GsdDescriptionWriter.Detail(ProfibusSlave(), GsdInstallState.NotInstalled);

            StringAssert.Contains(detail["note"]!.GetValue<string>(), "FindCatalogEntries", System.StringComparison.Ordinal);
            Assert.AreEqual(string.Empty, detail["headModules"]![0]!["typeIdentifier"]!.GetValue<string>());
        }
    }
}
