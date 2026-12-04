namespace TiaMcpServer.Gsd
{
    /// <summary>A device description file and the device it describes.</summary>
    public sealed class GsdSource
    {
        /// <summary>Creates a source.</summary>
        /// <param name="fileName">The file name, without a directory.</param>
        /// <param name="protocol">The fieldbus.</param>
        /// <param name="vendor">The manufacturer's name and number.</param>
        /// <param name="device">The device's family, number and description.</param>
        public GsdSource(string fileName, GsdProtocol protocol, GsdVendor vendor, GsdDevice device)
        {
            FileName = fileName ?? string.Empty;
            Protocol = protocol;
            Vendor = vendor;
            Device = device;
        }

        /// <summary>The file name, without a directory.</summary>
        public string FileName { get; }

        /// <summary>The fieldbus.</summary>
        public GsdProtocol Protocol { get; }

        /// <summary>The manufacturer.</summary>
        public GsdVendor Vendor { get; }

        /// <summary>The device.</summary>
        public GsdDevice Device { get; }

        /// <summary>The date the file name carries; empty for a PROFIBUS GSD.</summary>
        public string VersionStamp => GsdFileName.VersionStamp(FileName);

        /// <summary>The start of the catalogue type identifiers of its items.</summary>
        public string CatalogKey => GsdFileName.CatalogKey(FileName);
    }
}
