using System;
using System.IO;
using System.Linq;
using System.Text;
using TiaMcpServer.Gsd;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdInstallChecksTests
    {
        private const string GripperPicture = "GSDML-0ABC-0042-Gripper";
        private const string OlderGripper = "GSDML-V2.31-Acme-Gripper-20200101.xml";

        private string _root = string.Empty;
        private GsdCatalogFolders _folders = new GsdCatalogFolders(string.Empty, string.Empty, string.Empty);

        [TestInitialize]
        public void TestInit()
        {
            _root = Path.Combine(Path.GetTempPath(), "gsd-check-" + Guid.NewGuid().ToString("N"));
            _folders = new GsdCatalogFolders(Path.Combine(_root, "shipped"), Path.Combine(_root, "installed"), Path.Combine(_root, "compiled"));
            Directory.CreateDirectory(Path.Combine(_root, "download"));
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Directory.Delete(_root, true);
        }

        [TestMethod]
        public void PictureNames_AGsdml_AreItsGraphicFiles()
        {
            CollectionAssert.AreEqual(new[] { GripperPicture }, GsdPictureNames.Of(GsdProtocol.Profinet, GripperWithPicture()).ToArray());
        }

        [TestMethod]
        public void PictureNames_AProfibusGsd_AreItsBitmapKeywordsOnce()
        {
            var text = GsdSamples.Profibus + "\nBitmap_Device = \"ACME08n\"\nBitmap_Diag = \"ACME08s\"\nBitmap_SF = \"acme08s\"\n";

            CollectionAssert.AreEqual(new[] { "ACME08n", "ACME08s" }, GsdPictureNames.Of(GsdProtocol.Profibus, text).ToArray());
        }

        [TestMethod]
        public void Check_PictureNextToTheFileInLowerCase_IsPresent()
        {
            var path = Download(GsdSamples.GsdmlFileName, GripperWithPicture());
            File.WriteAllText(Path.Combine(_root, "download", GripperPicture.ToUpperInvariant() + ".BMP"), "x");

            var check = GsdInstallChecks.Check(path, _folders, Array.Empty<GsdFound>());

            Assert.IsTrue(check.Pictures.Single().IsPresent);
        }

        /// <remarks>Installing without the picture works but leaves the catalogue without one; the user must hear it first.</remarks>
        [TestMethod]
        public void Check_PictureMissing_SaysSoInTheVerdict()
        {
            var path = Download(GsdSamples.GsdmlFileName, GripperWithPicture());

            var check = GsdInstallChecks.Check(path, _folders, Array.Empty<GsdFound>());

            StringAssert.Contains(GsdInstallCheckWriter.Verdict(check), "1 picture(s)", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Check_AnotherRevisionInTheCatalogue_IsListedAsOtherVersion()
        {
            var path = Download(GsdSamples.GsdmlFileName, GsdSamples.Gsdml);
            var older = new GsdFound("older", true, GsdmlReader.Read(OlderGripper, GsdSamples.Gsdml));
            var unrelated = new GsdFound("slave", true, ProfibusGsdReader.Read(GsdSamples.ProfibusFileName, GsdSamples.Profibus));

            var check = GsdInstallChecks.Check(path, _folders, new[] { older, unrelated });

            Assert.AreEqual(OlderGripper, check.OtherVersions.Single().Description.Source.FileName);
        }

        [TestMethod]
        public void Write_NotInstalled_GivesTheFolderToChooseInTheDialog()
        {
            var path = Download(GsdSamples.GsdmlFileName, GsdSamples.Gsdml);

            var written = GsdInstallCheckWriter.Write(GsdInstallChecks.Check(path, _folders, Array.Empty<GsdFound>()));

            StringAssert.Contains(written["steps"]!.ToJsonString(), "download", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Write_AProfibusGsd_WarnsThatInstallingOverwritesTheSameName()
        {
            var path = Download(GsdSamples.ProfibusFileName, GsdSamples.Profibus);

            var written = GsdInstallCheckWriter.Write(GsdInstallChecks.Check(path, _folders, Array.Empty<GsdFound>()));

            StringAssert.Contains(written["steps"]!.ToJsonString(), "overwrites", StringComparison.Ordinal);
        }

        private static string GripperWithPicture()
        {
            return GsdSamples.Gsdml.Replace("</ApplicationProcess>", $"<GraphicsList><GraphicItem ID=\"G1\" GraphicFile=\"{GripperPicture}\"/></GraphicsList></ApplicationProcess>");
        }

        private string Download(string name, string text)
        {
            var path = Path.Combine(_root, "download", name);
            File.WriteAllText(path, text, Encoding.GetEncoding(28591));

            return path;
        }
    }
}
