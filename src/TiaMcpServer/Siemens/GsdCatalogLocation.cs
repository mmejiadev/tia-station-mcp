using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using TiaMcpServer.Gsd;

namespace TiaMcpServer.Siemens
{
    /// <summary>The folders where the TIA Portal this server drives keeps its device description files.</summary>
    /// <remarks>
    /// The installation folder comes from the registry: <c>_InstalledSW\TIAP&lt;version&gt;\Global</c>, value <c>Path</c>, which
    /// V21 has and which holds no <c>TIA_Opns</c> key (read on this machine, 2026-12-04); <c>TIA_Opns</c> is kept for V20. The
    /// user's files are under <c>ProgramData\Siemens\Automation\Portal V&lt;version&gt;\data</c>. Nothing here starts or asks TIA Portal.
    /// </remarks>
    public static class GsdCatalogLocation
    {
        /// <summary>The folders of this machine's TIA Portal.</summary>
        /// <returns>Its shipped, installed and compiled folders.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidState"/> when the TIA Portal version is not installed here.</exception>
        public static GsdCatalogFolders ForThisMachine()
        {
            var installation = InstallationFolder(Engineering.TiaMajorVersion);
            if (string.IsNullOrWhiteSpace(installation))
            {
                throw new PortalException(PortalErrorCode.InvalidState, $"TIA Portal V{Engineering.TiaMajorVersion} is not installed on this machine: no device description folders to read");
            }

            var data = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Siemens", "Automation", $"Portal V{Engineering.TiaMajorVersion}", "data");

            return new GsdCatalogFolders(
                Path.Combine(installation, "Data", "XDD", "GSD"),
                Path.Combine(data, "xdd", "gsd"),
                Path.Combine(data, "xddint"));
        }

        private static string? InstallationFolder(int version)
        {
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            {
                return new[] { "Global", "TIA_Opns" }
                    .Select(product => ReadPath(machine, $@"SOFTWARE\Siemens\Automation\_InstalledSW\TIAP{version}\{product}"))
                    .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && Directory.Exists(path));
            }
        }

        private static string? ReadPath(RegistryKey machine, string keyName)
        {
            using (var key = machine.OpenSubKey(keyName))
            {
                return key?.GetValue("Path")?.ToString();
            }
        }
    }
}
