namespace TiaMcpServer.Gsd
{
    /// <summary>The device a description file describes.</summary>
    public sealed class GsdDevice
    {
        /// <summary>Creates a device.</summary>
        /// <param name="id">The PROFINET device ID or the PROFIBUS ident number, e.g. <c>0x0001</c> or <c>0x8139</c>.</param>
        /// <param name="family">Its family, e.g. <c>I/O - Collaborative Robot</c>, or the PROFIBUS model name.</param>
        /// <param name="description">The file's own description of it.</param>
        public GsdDevice(string id, string family, string description)
        {
            Id = id ?? string.Empty;
            Family = family ?? string.Empty;
            Description = description ?? string.Empty;
        }

        /// <summary>The PROFINET device ID or the PROFIBUS ident number.</summary>
        public string Id { get; }

        /// <summary>Its family, or the PROFIBUS model name.</summary>
        public string Family { get; }

        /// <summary>The file's own description of it.</summary>
        public string Description { get; }
    }
}
