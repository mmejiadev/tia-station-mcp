namespace TiaMcpServer.Gsd
{
    /// <summary>The manufacturer a device description names.</summary>
    public sealed class GsdVendor
    {
        /// <summary>Creates a vendor.</summary>
        /// <param name="name">Its name.</param>
        /// <param name="id">Its PROFINET vendor ID (<c>0x0361</c>); empty for PROFIBUS.</param>
        public GsdVendor(string name, string id)
        {
            Name = name ?? string.Empty;
            Id = id ?? string.Empty;
        }

        /// <summary>Its name.</summary>
        public string Name { get; }

        /// <summary>Its PROFINET vendor ID; empty for PROFIBUS.</summary>
        public string Id { get; }
    }
}
