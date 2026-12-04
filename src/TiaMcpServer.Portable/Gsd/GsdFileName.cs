using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// The names a device description file must carry, and the names TIA Portal derives from them.
    /// </summary>
    /// <remarks>
    /// A GSDML file is named <c>GSDML-V&lt;schema&gt;-&lt;vendor&gt;-&lt;family&gt;-&lt;yyyymmdd&gt;[-hhmmss].xml</c>, where
    /// vendor and family may themselves hold hyphens (<c>gsdml-v2.1-abb-robotics-pnsw-device-20111221</c>). A PROFIBUS GSD
    /// is <c>&lt;name&gt;.gs?</c>, the last letter giving the language (<c>d</c> default, <c>e</c> English, <c>g</c> German...).
    /// Measured on TIA Portal V21, 2026-12-04: an installed GSDML lives in a folder named like the file in lower case without
    /// its extension, and its catalogue entries are <c>GSD:&lt;FILE NAME IN UPPER CASE&gt;/DAP/&lt;id&gt;</c> and <c>/M/&lt;id&gt;</c>.
    /// </remarks>
    public static class GsdFileName
    {
        /// <summary>The prefix every catalogue type identifier of a device description carries.</summary>
        public const string CatalogPrefix = "GSD:";

        private static readonly Regex GsdmlPattern = new Regex(
            @"^GSDML-V[0-9]+(\.[0-9]+)+-.+-[0-9]{8}(-[0-9]{6})?\.xml$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex ProfibusPattern = new Regex(
            @"^[A-Za-z0-9_]{1,32}\.gs[a-z]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Tells which fieldbus a file name belongs to.</summary>
        /// <param name="fileName">A file name without a directory.</param>
        /// <returns>The protocol, or <c>null</c> when the name is neither kind.</returns>
        public static GsdProtocol? ProtocolOf(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            if (GsdmlPattern.IsMatch(fileName))
            {
                return GsdProtocol.Profinet;
            }

            return ProfibusPattern.IsMatch(fileName) ? GsdProtocol.Profibus : null;
        }

        /// <summary>Checks a path names a device description file and returns its protocol.</summary>
        /// <param name="path">The file.</param>
        /// <returns>Its protocol.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when the name is neither kind.</exception>
        public static GsdProtocol Require(string path)
        {
            var name = Path.GetFileName(path ?? string.Empty);

            return ProtocolOf(name) ?? throw new PortalException(
                PortalErrorCode.InvalidParams,
                $"'{name}' is not a device description file name: a GSDML file is named like 'GSDML-V2.31-Vendor-Device-20160505.xml', a PROFIBUS GSD like 'SIEM8139.GSD'");
        }

        /// <summary>The start of every catalogue type identifier of a file's devices and modules.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>For example <c>GSD:GSDML-V2.31-UR-UR-20160505.XML</c>.</returns>
        public static string CatalogKey(string fileName)
        {
            return CatalogPrefix + Path.GetFileName(fileName).ToUpperInvariant();
        }

        /// <summary>The folder an installed GSDML file sits in, below the catalogue's GSD folder.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>The name in lower case, without its extension.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1308", Justification = "TIA Portal names the folder in lower case (measured 2026-12-04); this is a file name, not text compared across cultures.")]
        public static string InstalledFolderName(string fileName)
        {
            return Path.GetFileNameWithoutExtension(Path.GetFileName(fileName)).ToLowerInvariant();
        }

        /// <summary>The date a GSDML file name carries, the version TIA Portal and a vendor go by.</summary>
        /// <param name="fileName">A GSDML file name.</param>
        /// <returns><c>yyyymmdd</c>, with <c>-hhmmss</c> when the name has a time; empty for a PROFIBUS GSD.</returns>
        public static string VersionStamp(string fileName)
        {
            var parts = Path.GetFileNameWithoutExtension(fileName ?? string.Empty).Split('-');
            var date = Array.FindLastIndex(parts, part => part.Length == 8 && part.All(char.IsDigit));

            return date < 0 ? string.Empty : string.Join("-", parts.Skip(date));
        }
    }
}
