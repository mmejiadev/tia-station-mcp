using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TiaMcpServer.Gsd
{
    /// <summary>Checks a device description file before it is installed in TIA Portal.</summary>
    /// <remarks>
    /// Openness has no member that installs one (searched on V21, 2026-12-04), and copying it into the catalogue's folder is
    /// not enough: TIA Portal compiles what its "Manage general station description files" dialog installs. So the check does
    /// what can be done without TIA Portal - the file reads, its pictures are next to it, and what it would sit beside - and the
    /// dialog does the rest.
    /// </remarks>
    public static class GsdInstallChecks
    {
        private const int Latin1CodePage = 28591;

        /// <summary>Checks one file.</summary>
        /// <param name="path">The file.</param>
        /// <param name="folders">The catalogue's folders.</param>
        /// <param name="catalogue">The files already in the catalogue, as <see cref="GsdScanner"/> read them.</param>
        /// <returns>The check.</returns>
        /// <exception cref="TiaMcpServer.Siemens.PortalException"><see cref="TiaMcpServer.Siemens.PortalErrorCode.InvalidParams"/> when the file is not a readable device description.</exception>
        public static GsdInstallCheck Check(string path, GsdCatalogFolders folders, IEnumerable<GsdFound> catalogue)
        {
            if (folders == null || catalogue == null)
            {
                throw new ArgumentNullException(folders == null ? nameof(folders) : nameof(catalogue));
            }

            var file = new GsdFound(path, false, GsdFileLoader.Load(path));
            var source = file.Description.Source;
            var pictures = GsdFileAccess.Run(path, () => Pictures(path, source.Protocol));

            return new GsdInstallCheck(
                file,
                GsdInstallations.StateOf(folders, source.FileName),
                pictures,
                catalogue.Where(other => IsOtherVersionOf(other, source)).ToList());
        }

        private static List<GsdPicture> Pictures(string path, GsdProtocol protocol)
        {
            var text = protocol == GsdProtocol.Profinet
                ? GsdXml.Decode(File.ReadAllBytes(path))
                : Encoding.GetEncoding(Latin1CodePage).GetString(File.ReadAllBytes(path));
            var folder = Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty;
            var nearby = Directory.EnumerateFiles(folder).ToList();

            return GsdPictureNames.Of(protocol, text)
                .Select(name => new GsdPicture(name, nearby.FirstOrDefault(candidate => IsPictureOf(candidate, name)) ?? string.Empty))
                .ToList();
        }

        private static bool IsPictureOf(string candidate, string name)
        {
            return string.Equals(Path.GetFileNameWithoutExtension(candidate), name, StringComparison.OrdinalIgnoreCase)
                && GsdPictureNames.Extensions.Contains(Path.GetExtension(candidate), StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsOtherVersionOf(GsdFound other, GsdSource source)
        {
            var candidate = other.Description.Source;

            return candidate.Protocol == source.Protocol
                && string.Equals(candidate.Vendor.Id, source.Vendor.Id, StringComparison.OrdinalIgnoreCase)
                && string.Equals(candidate.Device.Id, source.Device.Id, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(candidate.FileName, source.FileName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
