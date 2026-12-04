namespace TiaMcpServer.Gsd
{
    /// <summary>One picture a device description file names.</summary>
    public sealed class GsdPicture
    {
        /// <summary>Creates the picture.</summary>
        /// <param name="name">Its name in the file, without extension.</param>
        /// <param name="path">Where it was found next to the file; empty when it was not.</param>
        public GsdPicture(string name, string path)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
        }

        /// <summary>Its name in the file, without extension.</summary>
        public string Name { get; }

        /// <summary>Where it was found; empty when it was not.</summary>
        public string Path { get; }

        /// <summary>True when the file was found next to the description.</summary>
        public bool IsPresent => Path.Length > 0;
    }
}
