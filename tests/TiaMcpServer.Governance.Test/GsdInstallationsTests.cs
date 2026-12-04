using System;
using System.IO;
using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>The layout is the one TIA Portal V21 wrote when the Universal Robots GSDML was installed (2026-12-04).</remarks>
    [TestClass]
    public sealed class GsdInstallationsTests
    {
        private const string Name = "GSDML-V2.31-UR-UR-20160505.xml";

        private string _root = string.Empty;
        private GsdCatalogFolders _folders = new GsdCatalogFolders(string.Empty, string.Empty, string.Empty);

        [TestInitialize]
        public void TestInit()
        {
            _root = Path.Combine(Path.GetTempPath(), "gsd-install-" + Guid.NewGuid().ToString("N"));
            _folders = new GsdCatalogFolders(Path.Combine(_root, "shipped"), Path.Combine(_root, "xdd", "gsd"), Path.Combine(_root, "xddint"));
            Directory.CreateDirectory(_folders.Shipped);
            Directory.CreateDirectory(_folders.Compiled);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Directory.Delete(_root, true);
        }

        [TestMethod]
        public void StateOf_NowhereOnDisk_IsNotInstalled()
        {
            Assert.AreEqual(GsdInstallState.NotInstalled, GsdInstallations.StateOf(_folders, Name));
        }

        [TestMethod]
        public void StateOf_CopiedInLowerCaseAndCompiled_IsInstalled()
        {
            Install(compiled: true);

            Assert.AreEqual(GsdInstallState.Installed, GsdInstallations.StateOf(_folders, Name));
        }

        /// <remarks>A copy TIA Portal never compiled puts nothing in the catalogue; saying "installed" would send AddDevice to fail.</remarks>
        [TestMethod]
        public void StateOf_CopiedButNeverCompiled_IsCopiedNotCompiled()
        {
            Install(compiled: false);

            Assert.AreEqual(GsdInstallState.CopiedNotCompiled, GsdInstallations.StateOf(_folders, Name));
        }

        [TestMethod]
        public void StateOf_AFileTiaPortalShips_IsShipped()
        {
            Directory.CreateDirectory(Path.Combine(_folders.Shipped, "siem8139.gsd"));
            File.WriteAllText(Path.Combine(_folders.Shipped, "siem8139.gsd", "siem8139.gsd"), "x");

            Assert.AreEqual(GsdInstallState.Shipped, GsdInstallations.StateOf(_folders, "SIEM8139.GSD"));
        }

        [TestMethod]
        public void ProjectGsdFolder_AProjectFile_GivesItsAdditionalFilesFolder()
        {
            var project = Path.Combine(_root, "Cell");
            Directory.CreateDirectory(project);
            File.WriteAllText(Path.Combine(project, "Cell.ap21"), string.Empty);

            Assert.AreEqual(Path.Combine(project, "AdditionalFiles", "GSD"), ProjectGsdFolder.Of(Path.Combine(project, "Cell.ap21")));
            Assert.AreEqual(Path.Combine(project, "AdditionalFiles", "GSD"), ProjectGsdFolder.Of(project));
        }

        [TestMethod]
        public void ProjectGsdFolder_AFolderWithoutAProject_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => ProjectGsdFolder.Of(_root));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        [TestMethod]
        public void ProjectGsdFolder_AnEmptyPath_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => ProjectGsdFolder.Of(" "));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        private void Install(bool compiled)
        {
            var folder = Path.Combine(_folders.Installed, "gsdml-v2.31-ur-ur-20160505");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "gsdml-v2.31-ur-ur-20160505.xml"), "x");

            if (compiled)
            {
                File.WriteAllText(Path.Combine(_folders.Compiled, "GSD_GSDML-V2.31-ur-UR-20160505.manifest"), "x");
            }
        }
    }
}
