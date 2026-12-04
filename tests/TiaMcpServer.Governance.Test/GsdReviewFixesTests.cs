using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using TiaMcpServer.Gsd;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <summary>One test per finding of the 2026-12-04 review of the GSD layer; each failed before its fix.</summary>
    [TestClass]
    public sealed class GsdReviewFixesTests
    {
        private string _root = string.Empty;

        [TestInitialize]
        public void TestInit()
        {
            _root = Path.Combine(Path.GetTempPath(), "gsd-review-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Directory.Delete(_root, true);
        }

        private static GsdItem Module(string id)
        {
            return GsdmlReader.Read(GsdSamples.GsdmlFileName, GsdReviewSamples.WithSharedSubmodules()).Modules.Single(module => module.Identity.Id == id);
        }

        [TestMethod]
        public void Read_ModuleFromAFixedSharedSubmodule_TakesItsSizesAndParameters()
        {
            var module = Module("M_Fixed");

            Assert.AreEqual(4, module.InputBytes);
            Assert.AreEqual(2, module.OutputBytes);
            Assert.AreEqual(200, module.ParameterRecords.Single().Index);
        }

        /// <remarks>Its size depends on the telegram plugged; 0 would be a confident wrong answer.</remarks>
        [TestMethod]
        public void Read_ModuleWithASubmoduleToChoose_HasNoKnownSize()
        {
            var module = Module("M_Choice");

            Assert.IsNull(module.InputBytes);
            Assert.IsNull(module.OutputBytes);
        }

        [TestMethod]
        public void Read_ChangeableZero_IsFixed()
        {
            var parameter = Module("M_Fixed").ParameterRecords.Single().Parameters.Single();

            Assert.IsFalse(parameter.Values.IsChangeable);
        }

        [TestMethod]
        public void Scan_AFolderItMayNotOpen_IsReportedAndTheRestIsRead()
        {
            File.WriteAllText(Path.Combine(_root, GsdSamples.GsdmlFileName), GsdSamples.Gsdml);
            var locked = Directory.CreateDirectory(Path.Combine(_root, "locked"));
            var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().Name, FileSystemRights.ListDirectory, AccessControlType.Deny);
            SetRule(locked, rule, add: true);

            try
            {
                var scan = GsdScanner.Scan(new[] { new GsdFolder(_root, false) });

                Assert.AreEqual(1, scan.Found.Count);
                Assert.AreEqual(locked.FullName, scan.Unreadable.Single().Path);
            }
            finally
            {
                SetRule(locked, rule, add: false);
            }
        }

        [TestMethod]
        public void ProjectGsdFolder_APathWindowsRejects_ThrowsInvalidParams()
        {
            var failure = Assert.ThrowsException<PortalException>(() => ProjectGsdFolder.Of("C:/a:b"));

            Assert.AreEqual(PortalErrorCode.InvalidParams, failure.Code);
        }

        [TestMethod]
        public void Load_AFileThatCannotBeRead_ThrowsExportFailed()
        {
            var path = Path.Combine(_root, GsdSamples.GsdmlFileName);
            File.WriteAllText(path, GsdSamples.Gsdml);

            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var failure = Assert.ThrowsException<PortalException>(() => GsdFileLoader.Load(path));

                Assert.AreEqual(PortalErrorCode.ExportFailed, failure.Code);
            }
        }

        /// <remarks>How TIA Portal names a compiled PROFIBUS GSD is not measured; the state must say so.</remarks>
        [TestMethod]
        public void StateOf_ACopiedProfibusGsdWithoutAKnownPackage_IsUnverified()
        {
            var folders = Folders();
            Directory.CreateDirectory(Path.Combine(folders.Installed, "acme0815.gsd"));
            File.WriteAllText(Path.Combine(folders.Installed, "acme0815.gsd", "acme0815.gsd"), "x");

            Assert.AreEqual(GsdInstallState.Unverified, GsdInstallations.StateOf(folders, GsdSamples.ProfibusFileName));
        }

        [TestMethod]
        public void StateOf_AProfibusPackageNamedWithItsExtension_IsInstalled()
        {
            var folders = Folders();
            Directory.CreateDirectory(Path.Combine(folders.Installed, "acme0815.gsd"));
            File.WriteAllText(Path.Combine(folders.Installed, "acme0815.gsd", "acme0815.gsd"), "x");
            File.WriteAllText(Path.Combine(folders.Compiled, "GSD_ACME0815.GSD.manifest"), "x");

            Assert.AreEqual(GsdInstallState.Installed, GsdInstallations.StateOf(folders, GsdSamples.ProfibusFileName));
        }

        [TestMethod]
        public void Decode_ABitAreaCrossingItsByte_IsNotRead()
        {
            var record = new GsdParameterRecord(1, 2, "R", new[] { new GsdParameter("Wide", new GsdParameterPosition(0, 6, 4, "BitArea"), new GsdParameterValues("0", string.Empty, Array.Empty<System.Collections.Generic.KeyValuePair<string, string>>(), true)) });

            Assert.IsNull(GsdParameterCodec.Decode(record, new byte[] { 0xFF, 0xFF }).Single().Value);
        }

        [TestMethod]
        public void Find_AShortWord_MatchesTheStartOfAWordOnly()
        {
            var security = new GsdFound("a", true, GsdmlReader.Read("GSDML-V2.3-Acme-Security-20200101.xml", GsdSamples.Gsdml));

            Assert.AreEqual(0, GsdSearch.Find(new[] { security }, "UR").Count);
            Assert.AreEqual(1, GsdSearch.Find(new[] { security }, "secur").Count);
        }

        [TestMethod]
        public void Verdict_AnUnrecognisedState_ThrowsInvalidState()
        {
            var path = Path.Combine(_root, GsdSamples.GsdmlFileName);
            File.WriteAllText(path, GsdSamples.Gsdml);
            var check = GsdInstallChecks.Check(path, Folders(), Array.Empty<GsdFound>());
            var unknown = new GsdInstallCheck(check.File, (GsdInstallState)99, check.Pictures, check.OtherVersions);

            var failure = Assert.ThrowsException<PortalException>(() => GsdInstallCheckWriter.Verdict(unknown));

            Assert.AreEqual(PortalErrorCode.InvalidState, failure.Code);
        }

        private GsdCatalogFolders Folders()
        {
            var folders = new GsdCatalogFolders(Path.Combine(_root, "shipped"), Path.Combine(_root, "installed"), Path.Combine(_root, "compiled"));
            Directory.CreateDirectory(folders.Installed);
            Directory.CreateDirectory(folders.Compiled);

            return folders;
        }

        private static void SetRule(DirectoryInfo folder, FileSystemAccessRule rule, bool add)
        {
            var security = folder.GetAccessControl();
            if (add)
            {
                security.AddAccessRule(rule);
            }
            else
            {
                security.RemoveAccessRule(rule);
            }

            folder.SetAccessControl(security);
        }
    }
}
