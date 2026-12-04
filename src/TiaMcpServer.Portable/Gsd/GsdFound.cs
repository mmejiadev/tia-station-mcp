namespace TiaMcpServer.Gsd
{
    /// <summary>A device description file found on disk, and what it says.</summary>
    public sealed class GsdFound
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="path">Where the file is.</param>
        /// <param name="isInstalled">True when it is in a folder TIA Portal's catalogue reads.</param>
        /// <param name="description">What it describes.</param>
        public GsdFound(string path, bool isInstalled, GsdDescription description)
        {
            Path = path ?? string.Empty;
            IsInstalled = isInstalled;
            Description = description;
        }

        /// <summary>Where the file is.</summary>
        public string Path { get; }

        /// <summary>True when it is in a folder TIA Portal's catalogue reads.</summary>
        public bool IsInstalled { get; }

        /// <summary>What it describes.</summary>
        public GsdDescription Description { get; }
    }
}
