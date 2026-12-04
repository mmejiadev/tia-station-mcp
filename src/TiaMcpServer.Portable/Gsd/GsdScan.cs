using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>The device description files found in some folders, and those that could not be read.</summary>
    public sealed class GsdScan
    {
        /// <summary>Creates a scan result.</summary>
        /// <param name="found">The files read.</param>
        /// <param name="unreadable">The files that carried a device description name and could not be read, and the folders that could not be opened.</param>
        /// <param name="isTruncated">True when the scan stopped at a limit before it had seen everything.</param>
        public GsdScan(IReadOnlyList<GsdFound> found, IReadOnlyList<GsdUnreadable> unreadable, bool isTruncated = false)
        {
            IsTruncated = isTruncated;
            Found = found ?? new List<GsdFound>();
            Unreadable = unreadable ?? new List<GsdUnreadable>();
        }

        /// <summary>The files read.</summary>
        public IReadOnlyList<GsdFound> Found { get; }

        /// <summary>The files that could not be read: reported, never skipped silently.</summary>
        public IReadOnlyList<GsdUnreadable> Unreadable { get; }

        /// <summary>True when the scan stopped at <see cref="GsdScanner.MaximumFiles"/> or <see cref="GsdFolderWalk.MaximumFolders"/>.</summary>
        public bool IsTruncated { get; }
    }
}
