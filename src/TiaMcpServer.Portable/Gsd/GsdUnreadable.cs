namespace TiaMcpServer.Gsd
{
    /// <summary>A file with a device description name that could not be read, and why.</summary>
    public sealed class GsdUnreadable
    {
        /// <summary>Creates the record of a file that could not be read.</summary>
        /// <param name="path">The file.</param>
        /// <param name="reason">Why it could not be read.</param>
        public GsdUnreadable(string path, string reason)
        {
            Path = path ?? string.Empty;
            Reason = reason ?? string.Empty;
        }

        /// <summary>The file.</summary>
        public string Path { get; }

        /// <summary>Why it could not be read.</summary>
        public string Reason { get; }
    }
}
