namespace TiaMcpServer.Gsd
{
    /// <summary>A folder to look for device description files in, and whether TIA Portal's catalogue reads it.</summary>
    public sealed class GsdFolder
    {
        /// <summary>Creates a folder to search.</summary>
        /// <param name="path">The folder; its sub-folders are searched too.</param>
        /// <param name="isInstalled">True for a folder TIA Portal's catalogue reads.</param>
        public GsdFolder(string path, bool isInstalled)
        {
            Path = path ?? string.Empty;
            IsInstalled = isInstalled;
        }

        /// <summary>The folder.</summary>
        public string Path { get; }

        /// <summary>True for a folder TIA Portal's catalogue reads.</summary>
        public bool IsInstalled { get; }
    }
}
