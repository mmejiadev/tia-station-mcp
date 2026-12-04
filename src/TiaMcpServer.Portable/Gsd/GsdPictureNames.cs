using System;
using System.Collections.Generic;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>The pictures a device description file names, which TIA Portal installs next to it.</summary>
    /// <remarks>
    /// A GSDML names them in <c>GraphicItem GraphicFile="..."</c>, a PROFIBUS GSD in <c>Bitmap_Device</c>, <c>Bitmap_Diag</c> and
    /// <c>Bitmap_SF</c>, both without extension. TIA Portal V21 stored them as <c>&lt;name&gt;.bmp</c> for a GSDML and
    /// <c>&lt;name&gt;.dib</c> for the PROFIBUS files it ships, in lower case (seen on this machine, 2026-12-04).
    /// </remarks>
    public static class GsdPictureNames
    {
        /// <summary>The extensions a picture is looked for with.</summary>
        public static readonly IReadOnlyList<string> Extensions = new[] { ".bmp", ".dib" };

        private static readonly string[] ProfibusKeys = { "Bitmap_Device", "Bitmap_Diag", "Bitmap_SF" };

        /// <summary>The picture names in one file, each once.</summary>
        /// <param name="protocol">What kind of file it is.</param>
        /// <param name="text">Its text.</param>
        /// <returns>The names, without extension.</returns>
        public static IReadOnlyList<string> Of(GsdProtocol protocol, string text)
        {
            var names = protocol == GsdProtocol.Profinet ? FromGsdml(text) : FromProfibus(text);

            return names.Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static IEnumerable<string> FromGsdml(string text)
        {
            return GsdXml.All(GsdXml.Parse(text), "GraphicItem").Select(item => GsdXml.Attribute(item, "GraphicFile").Trim());
        }

        private static IEnumerable<string> FromProfibus(string text)
        {
            return ProfibusGsdLines.Split(text)
                .Select(ProfibusGsdKeyword.Parse)
                .Where(keyword => keyword != null && ProfibusKeys.Any(keyword.Is))
                .Select(keyword => keyword!.Text.Trim());
        }
    }
}
