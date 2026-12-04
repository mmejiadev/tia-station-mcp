using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>Tells, from the files on disk alone, whether a device description is in TIA Portal's catalogue.</summary>
    /// <remarks>
    /// The folders are read once, when the index is built, and every name is then looked up in memory. Names are compared
    /// without regard to case: TIA Portal writes the installed copy in lower case and the compiled package with the case of
    /// its own reading (<c>GSD_GSDML-V2.31-ur-UR-20160505.manifest</c>, measured for a GSDML on V21). How TIA Portal names
    /// the compiled package of a PROFIBUS GSD is not measured, so a copied PROFIBUS file whose package is not found under
    /// either plausible name is <see cref="GsdInstallState.Unverified"/>, never a confident answer.
    /// </remarks>
    public sealed class GsdInstallations
    {
        private const string CompiledPrefix = "GSD_";
        private const string CompiledSuffix = ".manifest";

        private readonly HashSet<string> _shipped;
        private readonly HashSet<string> _installed;
        private readonly HashSet<string> _compiled;

        private GsdInstallations(HashSet<string> shipped, HashSet<string> installed, HashSet<string> compiled)
        {
            _shipped = shipped;
            _installed = installed;
            _compiled = compiled;
        }

        /// <summary>Reads the catalogue's folders once.</summary>
        /// <param name="folders">The installation's folders.</param>
        /// <returns>The index.</returns>
        public static GsdInstallations Read(GsdCatalogFolders folders)
        {
            if (folders == null)
            {
                throw new ArgumentNullException(nameof(folders));
            }

            return new GsdInstallations(NamesUnder(folders.Shipped), NamesUnder(folders.Installed), CompiledIn(folders.Compiled));
        }

        /// <summary>The state of one file name, reading the folders for it alone.</summary>
        /// <param name="folders">The installation's folders.</param>
        /// <param name="fileName">The device description's file name.</param>
        /// <returns>Its state.</returns>
        public static GsdInstallState StateOf(GsdCatalogFolders folders, string fileName)
        {
            return Read(folders).StateOf(fileName);
        }

        /// <summary>The state of one file name.</summary>
        /// <param name="fileName">The device description's file name.</param>
        /// <returns>Its state.</returns>
        public GsdInstallState StateOf(string fileName)
        {
            var name = Path.GetFileName(fileName ?? string.Empty);
            if (_shipped.Contains(name))
            {
                return GsdInstallState.Shipped;
            }

            if (!_installed.Contains(name))
            {
                return GsdInstallState.NotInstalled;
            }

            return IsCompiled(name) ? GsdInstallState.Installed : StateOfACopy(name);
        }

        private bool IsCompiled(string name)
        {
            return _compiled.Contains(Path.GetFileNameWithoutExtension(name)) || _compiled.Contains(name);
        }

        private static GsdInstallState StateOfACopy(string name)
        {
            return GsdFileName.ProtocolOf(name) == GsdProtocol.Profibus ? GsdInstallState.Unverified : GsdInstallState.CopiedNotCompiled;
        }

        private static HashSet<string> NamesUnder(string folder)
        {
            return new HashSet<string>(new GsdFolderWalk().FilesUnder(folder).Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
        }

        private static HashSet<string> CompiledIn(string folder)
        {
            var manifests = GsdFileAccess.Run(folder, () => Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, CompiledPrefix + "*" + CompiledSuffix, SearchOption.TopDirectoryOnly).ToList()
                : new List<string>());
            var names = manifests.Select(path => Path.GetFileName(path))
                .Select(file => file.Substring(CompiledPrefix.Length, file.Length - CompiledPrefix.Length - CompiledSuffix.Length));

            return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        }
    }
}
