namespace TiaMcpServer.Gsd
{
    /// <summary>Whether a device description file is in TIA Portal's hardware catalogue on this machine.</summary>
    public enum GsdInstallState
    {
        /// <summary>Nowhere TIA Portal reads it: install it through Options &gt; Manage general station description files.</summary>
        NotInstalled,

        /// <summary>Shipped with TIA Portal.</summary>
        Shipped,

        /// <summary>Installed and compiled: its devices are in the catalogue.</summary>
        Installed,

        /// <summary>Copied into the catalogue's folder but never compiled by TIA Portal, so its devices are not in the catalogue.</summary>
        CopiedNotCompiled,

        /// <summary>A PROFIBUS GSD copied into the catalogue's folder whose compiled form was not recognised: how TIA Portal names it is not measured, so whether its slaves are in the catalogue is not known. FindCatalogEntries answers it.</summary>
        Unverified
    }
}
