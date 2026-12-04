using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>Walks folders one level at a time, for files with a device description name.</summary>
    /// <remarks>
    /// <c>Directory.EnumerateFiles(..., AllDirectories)</c> throws on the first folder it may not open, and does so lazily, in
    /// whatever loop consumes it; a user's Documents folder has such junctions ("My Music"). So each folder is opened on its
    /// own, one that fails is reported and skipped, links are not followed (they can loop or lead off the disk), and the walk
    /// stops after <see cref="MaximumFolders"/> folders, so a folder given by mistake (<c>C:\</c>) cannot keep the server busy.
    /// </remarks>
    public sealed class GsdFolderWalk
    {
        /// <summary>The most folders one walk opens.</summary>
        public const int MaximumFolders = 5000;

        private readonly List<GsdUnreadable> _skipped = new List<GsdUnreadable>();

        /// <summary>Folders that could not be opened, with the reason.</summary>
        public IReadOnlyList<GsdUnreadable> Skipped => _skipped;

        /// <summary>True when the walk stopped at <see cref="MaximumFolders"/>.</summary>
        public bool IsTruncated { get; private set; }

        /// <summary>The files under one folder whose name is a device description's.</summary>
        /// <param name="root">The folder; one that does not exist gives nothing.</param>
        /// <returns>The files, lazily.</returns>
        public IEnumerable<string> FilesUnder(string root)
        {
            var pending = new Queue<string>();
            if (Directory.Exists(root))
            {
                pending.Enqueue(root);
            }

            var opened = 0;
            while (pending.Count > 0)
            {
                if (++opened > MaximumFolders)
                {
                    IsTruncated = true;
                    yield break;
                }

                foreach (var file in Open(pending.Dequeue(), pending))
                {
                    yield return file;
                }
            }
        }

        private List<string> Open(string folder, Queue<string> pending)
        {
            try
            {
                foreach (var child in Directory.EnumerateDirectories(folder).Where(child => !IsLink(child)))
                {
                    pending.Enqueue(child);
                }

                return Directory.EnumerateFiles(folder).Where(path => GsdFileName.ProtocolOf(Path.GetFileName(path)) != null).ToList();
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException || failure is System.Security.SecurityException)
            {
                _skipped.Add(new GsdUnreadable(folder, "Folder could not be opened: " + failure.Message));

                return new List<string>();
            }
        }

        private static bool IsLink(string folder)
        {
            return (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0;
        }
    }
}
