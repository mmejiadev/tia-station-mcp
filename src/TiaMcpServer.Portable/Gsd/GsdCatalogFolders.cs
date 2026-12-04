namespace TiaMcpServer.Gsd
{
    /// <summary>Where one TIA Portal installation keeps its device description files.</summary>
    /// <remarks>
    /// Measured on TIA Portal V21, 2026-12-04, from the files written when a GSDML was installed through Options &gt; Manage
    /// general station description files: the file is copied, in lower case, to <c>ProgramData\...\data\xdd\gsd\&lt;name&gt;</c>,
    /// and TIA Portal compiles it into <c>data\xddint\GSD_&lt;name&gt;.manifest</c> and <c>.mdd.bin.pkg</c>, adds catalogue entries
    /// under <c>data\hwcn</c> and rebuilds its hardware cache. Only a compiled file is in the catalogue. The files shipped with
    /// TIA Portal are under its installation folder, <c>Data\XDD\GSD</c>.
    /// </remarks>
    public sealed class GsdCatalogFolders
    {
        /// <summary>Creates the folders of one installation.</summary>
        /// <param name="shipped">The files shipped with TIA Portal, e.g. <c>C:\Program Files\Siemens\Automation\Portal V21\Data\XDD\GSD</c>.</param>
        /// <param name="installed">The files a user installed, e.g. <c>C:\ProgramData\Siemens\Automation\Portal V21\data\xdd\gsd</c>.</param>
        /// <param name="compiled">What TIA Portal compiled them into, e.g. <c>C:\ProgramData\Siemens\Automation\Portal V21\data\xddint</c>.</param>
        public GsdCatalogFolders(string shipped, string installed, string compiled)
        {
            Shipped = shipped ?? string.Empty;
            Installed = installed ?? string.Empty;
            Compiled = compiled ?? string.Empty;
        }

        /// <summary>The files shipped with TIA Portal.</summary>
        public string Shipped { get; }

        /// <summary>The files a user installed.</summary>
        public string Installed { get; }

        /// <summary>What TIA Portal compiled the installed files into.</summary>
        public string Compiled { get; }
    }
}
