using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>Finds and reads every device description file in some folders.</summary>
    /// <remarks>
    /// TIA Portal V21 keeps the files it ships under <c>Portal V21\Data\XDD\GSD</c> (about 150) and the ones a user installs
    /// under <c>ProgramData\Siemens\Automation\Portal V21\data\xdd\gsd</c>, one folder per file. A file that fails to read is
    /// listed with its reason; the scan goes on, because one vendor's broken file must not hide the others.
    /// </remarks>
    public static class GsdScanner
    {
        /// <summary>The most files one scan reads, so a folder the caller gives by mistake cannot keep the server busy.</summary>
        public const int MaximumFiles = 2000;

        /// <summary>Reads every device description file in the folders and their sub-folders.</summary>
        /// <param name="folders">The folders; one that does not exist is skipped.</param>
        /// <returns>What was read and what could not be.</returns>
        public static GsdScan Scan(IEnumerable<GsdFolder> folders)
        {
            var walk = new GsdFolderWalk();
            var found = new List<GsdFound>();
            var unreadable = new List<GsdUnreadable>();
            var files = FilesIn(folders, walk).Take(MaximumFiles + 1).ToList();

            foreach (var (path, isInstalled) in files.Take(MaximumFiles))
            {
                try
                {
                    found.Add(new GsdFound(path, isInstalled, GsdFileLoader.Load(path)));
                }
                catch (Exception failure) when (failure is PortalException || failure is IOException || failure is UnauthorizedAccessException)
                {
                    unreadable.Add(new GsdUnreadable(path, failure.Message));
                }
            }

            return new GsdScan(found, unreadable.Concat(walk.Skipped).ToList(), walk.IsTruncated || files.Count > MaximumFiles);
        }

        private static IEnumerable<(string Path, bool IsInstalled)> FilesIn(IEnumerable<GsdFolder> folders, GsdFolderWalk walk)
        {
            return (folders ?? Enumerable.Empty<GsdFolder>())
                .SelectMany(folder => walk.FilesUnder(folder.Path)
                    .Where(IsDefaultLanguage)
                    .Select(path => (path, folder.IsInstalled)));
        }

        /// <remarks>
        /// A PROFIBUS GSD comes as one file per language (<c>.gsd</c> default, <c>.gse</c> English, <c>.gsg</c> German...)
        /// describing the same slave, so one stands for the set: the default, else the English, else the first by name.
        /// TIA Portal V21 ships 76 slaves as five language files and no default one.
        /// </remarks>
        private static bool IsDefaultLanguage(string path)
        {
            if (GsdFileName.ProtocolOf(Path.GetFileName(path)) == GsdProtocol.Profinet)
            {
                return true;
            }

            var siblings = Directory.EnumerateFiles(Path.GetDirectoryName(path) ?? ".", Path.GetFileNameWithoutExtension(path) + ".gs?")
                .Where(sibling => GsdFileName.ProtocolOf(Path.GetFileName(sibling)) == GsdProtocol.Profibus)
                .OrderBy(LanguageRank)
                .ThenBy(sibling => sibling, StringComparer.OrdinalIgnoreCase);

            return string.Equals(siblings.FirstOrDefault(), path, StringComparison.OrdinalIgnoreCase);
        }

        private static int LanguageRank(string path)
        {
            var extension = Path.GetExtension(path).ToUpperInvariant();

            return extension == ".GSD" ? 0 : extension == ".GSE" ? 1 : 2;
        }
    }
}
