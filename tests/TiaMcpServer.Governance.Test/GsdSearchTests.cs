using System;
using System.IO;
using System.Linq;
using System.Text;
using TiaMcpServer.Gsd;

namespace TiaMcpServer.Governance.Tests
{
    [TestClass]
    public sealed class GsdSearchTests
    {
        private string _folder = string.Empty;

        [TestInitialize]
        public void TestInit()
        {
            _folder = Path.Combine(Path.GetTempPath(), "gsd-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_folder, "a"));
            File.WriteAllText(Path.Combine(_folder, "a", GsdSamples.GsdmlFileName), GsdSamples.Gsdml, Encoding.GetEncoding(28591));
            File.WriteAllText(Path.Combine(_folder, "a", "GSDML-V2.31-Acme-Gripper-20250101.xml"), GsdSamples.Gsdml, Encoding.GetEncoding(28591));
            File.WriteAllText(Path.Combine(_folder, GsdSamples.ProfibusFileName), GsdSamples.Profibus);
            File.WriteAllText(Path.Combine(_folder, "ACME0815.GSE"), GsdSamples.Profibus);
            File.WriteAllText(Path.Combine(_folder, "GSDML-V2.3-Broken-Thing-20200101.xml"), "<not xml");
            File.WriteAllText(Path.Combine(_folder, "notes.txt"), "nothing");
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Directory.Delete(_folder, true);
        }

        [TestMethod]
        public void Scan_AFolder_ReadsEveryDescriptionAndReportsTheBrokenOne()
        {
            var scan = GsdScanner.Scan(new[] { new GsdFolder(_folder, false), new GsdFolder(Path.Combine(_folder, "missing"), true) });

            Assert.AreEqual(3, scan.Found.Count, string.Join(", ", scan.Found.Select(found => found.Path)));
            Assert.AreEqual("GSDML-V2.3-Broken-Thing-20200101.xml", Path.GetFileName(scan.Unreadable.Single().Path));
        }

        /// <remarks>TIA Portal V21 ships 76 PROFIBUS slaves as language files with no default one.</remarks>
        [TestMethod]
        public void Scan_LanguageFilesWithoutADefault_CountTheSlaveOnceInEnglish()
        {
            var folder = Path.Combine(_folder, "languages");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "ACME0999.GSG"), GsdSamples.Profibus);
            File.WriteAllText(Path.Combine(folder, "ACME0999.GSE"), GsdSamples.Profibus);
            File.WriteAllText(Path.Combine(folder, "ACME0999.GSF"), GsdSamples.Profibus);

            var scan = GsdScanner.Scan(new[] { new GsdFolder(folder, false) });

            Assert.AreEqual("ACME0999.GSE", Path.GetFileName(scan.Found.Single().Path));
        }

        [TestMethod]
        public void Scan_AGsdmlInItsDeclaredEncoding_KeepsItsAccents()
        {
            var scan = GsdScanner.Scan(new[] { new GsdFolder(_folder, true) });

            var gripper = scan.Found.First(found => found.Description.Source.Protocol == GsdProtocol.Profinet);
            Assert.AreEqual("Electric gripper, Größe 2", gripper.Description.Source.Device.Description);
            Assert.IsTrue(gripper.IsInstalled);
        }

        [TestMethod]
        [DataRow("acme gripper")]
        [DataRow("ACM-STATE")]
        [DataRow("0x0ABC")]
        public void Find_WhatAPersonKnows_FindsTheGripperNewestFirst(string query)
        {
            var found = GsdSearch.Find(GsdScanner.Scan(new[] { new GsdFolder(_folder, false) }).Found, query);

            Assert.AreEqual(2, found.Count);
            Assert.AreEqual("20250101", found[0].Description.Source.VersionStamp);
        }

        [TestMethod]
        public void Find_AnOrderNumberWithSpacesAndDashes_FindsTheValveIsland()
        {
            var found = GsdSearch.Find(GsdScanner.Scan(new[] { new GsdFolder(_folder, false) }).Found, "acm vi16");

            Assert.AreEqual("ACME0815.GSD", found.Single().Description.Source.FileName);
        }

        [TestMethod]
        public void Find_WordsNoFileHasTogether_FindsNothing()
        {
            var found = GsdSearch.Find(GsdScanner.Scan(new[] { new GsdFolder(_folder, false) }).Found, "gripper valve");

            Assert.AreEqual(0, found.Count);
        }
    }
}
