using System;
using System.IO;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Test
{
    /// <summary>
    /// A third-party device from an installed GSDML file: found in the catalogue, added, wired to
    /// the PLC, given a module and compiled.
    /// </summary>
    /// <remarks>
    /// Needs the Universal Robots GSDML (gsdml-v2.31-ur-ur-20160505) installed in TIA Portal, which
    /// no Openness member found so far can do. Identifiers are taken from the catalogue.
    /// </remarks>
    [TestClass]
    [DoNotParallelize]
    public sealed class Test85GsdDevices
    {
        private const string GsdFilter = "GSDML-V2.31-UR";
        private const string AccessPointSuffix = "/DAP/DAP 1";
        private const string StateModuleSuffix = "/M/ID_Mod_11";
        private const string DeviceName = "Robot_UR";
        private const string RackItem = DeviceName + "/" + DeviceName;
        private const string ModuleName = "State_1";
        private const string IoSystemName = "Gsd_IO";

        private string _directory = string.Empty;
        private string _backup = string.Empty;

        [TestInitialize]
        public void TestInit()
        {
            _directory = AssemblyHooks.CreateTestDirectory();
            _backup = Path.Combine(_directory, "backup");
            AssemblyHooks.SharedPortal.RetrieveProject(Settings.Project1ArchivePath, Path.Combine(_directory, "project"));
        }

        [TestCleanup]
        public void TestCleanup()
        {
            AssemblyHooks.SharedPortal.CloseProject();
        }

        [TestMethod]
        public void AddDevice_InstalledGsdFromTheCatalogue_AddsIt()
        {
            AssemblyHooks.SharedPortal.AddDevice(CataloguedType(AccessPointSuffix), DeviceName);

            Assert.IsTrue(AssemblyHooks.SharedPortal.GetDevices().Any(device => device.Name == DeviceName));
        }

        [TestMethod]
        public void PlugModule_OnAGsdDevice_OccupiesTheSlot()
        {
            AssemblyHooks.SharedPortal.AddDevice(CataloguedType(AccessPointSuffix), DeviceName);

            AssemblyHooks.SharedPortal.PlugModule(RackItem, new ModuleToPlug(CataloguedType(StateModuleSuffix), ModuleName, 1), _backup);

            var slot = AssemblyHooks.SharedPortal.GetPlugLocations(RackItem).Single(found => found.PositionNumber == 1);
            Assert.AreEqual(ModuleName, slot.OccupantName);
        }

        [TestMethod]
        public void CompileHardware_GsdDeviceInAnIoSystem_AddsNoError()
        {
            var portal = AssemblyHooks.SharedPortal;
            var errorsBefore = portal.CompileHardware(Settings.Project1PlcSoftwarePath0).ErrorCount;
            portal.AddDevice(CataloguedType(AccessPointSuffix), DeviceName);

            JoinThePlcIoSystem();
            portal.PlugModule(RackItem, new ModuleToPlug(CataloguedType(StateModuleSuffix), ModuleName, 1), _backup);

            Assert.IsTrue(RobotNode().IsConnected, "the GSD device is on no subnet");
            Assert.AreEqual(errorsBefore, portal.CompileHardware(Settings.Project1PlcSoftwarePath0).ErrorCount);
        }

        private static string CataloguedType(string suffix)
        {
            return AssemblyHooks.SharedPortal.FindCatalogEntries(GsdFilter).Entries
                .Single(entry => entry.TypeIdentifier.EndsWith(suffix, StringComparison.Ordinal))
                .TypeIdentifier;
        }

        private static NetworkNodeInfo RobotNode()
        {
            return AssemblyHooks.SharedPortal.GetNetworkTopology()
                .Single(node => node.DevicePath.StartsWith(DeviceName, StringComparison.Ordinal));
        }

        private void JoinThePlcIoSystem()
        {
            var portal = AssemblyHooks.SharedPortal;
            var subnet = portal.CreateIoSystem(Settings.Project1PlcSoftwarePath0, IoSystemName, _backup);
            var node = RobotNode();
            portal.ConnectDeviceToSubnet(node.DevicePath, node.InterfaceName, subnet, _backup);
            portal.AssignDeviceToIoSystem(node.DevicePath, IoSystemName, _backup);
        }
    }
}
