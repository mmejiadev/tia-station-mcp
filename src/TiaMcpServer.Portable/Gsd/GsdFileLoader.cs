using System.IO;
using System.Text;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>Reads a device description file from disk, as GSDML or PROFIBUS GSD according to its name.</summary>
    /// <remarks>
    /// A GSDML file declares its own encoding, so it is handed to the XML reader as bytes. A PROFIBUS GSD is plain text from
    /// before Unicode, read as ISO 8859-1, which every byte decodes in.
    /// </remarks>
    public static class GsdFileLoader
    {
        private const int Latin1CodePage = 28591;

        /// <summary>Reads one file.</summary>
        /// <param name="path">The file.</param>
        /// <returns>What it describes.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when the path, the name or the content is not a device description's, or the file is missing or too large; <see cref="PortalErrorCode.ExportFailed"/> when it cannot be read.</exception>
        public static GsdDescription Load(string path)
        {
            return GsdFileAccess.Run(path, () => Read(path));
        }

        private static GsdDescription Read(string path)
        {
            var protocol = GsdFileName.Require(path);
            var file = new FileInfo(path);

            if (!file.Exists)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"No such file: {path}");
            }

            if (file.Length > GsdXml.MaximumBytes)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{file.Name}' is {file.Length} bytes, more than any device description should be");
            }

            var bytes = File.ReadAllBytes(path);

            return protocol == GsdProtocol.Profinet
                ? GsdmlReader.Read(file.Name, GsdXml.Decode(bytes))
                : ProfibusGsdReader.Read(file.Name, Encoding.GetEncoding(Latin1CodePage).GetString(bytes));
        }
    }
}
