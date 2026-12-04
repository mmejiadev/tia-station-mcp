using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// Reading a GSDML file safely, and finding elements in it by local name.
    /// </summary>
    /// <remarks>
    /// A GSDML file comes from a vendor's website or a USB stick: it is data, never trusted. DTDs are refused and nothing
    /// external is resolved, so a file cannot make the server read another file or expand entities without end. Elements are
    /// matched by local name because the namespace changed between schema versions and the structure did not.
    /// </remarks>
    internal static class GsdXml
    {
        /// <summary>The largest file read: the biggest GSDML installed with TIA Portal V21 is a few megabytes.</summary>
        public const long MaximumBytes = 32L * 1024 * 1024;

        public static XDocument Parse(string text)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaximumBytes
            };

            try
            {
                using var reader = XmlReader.Create(new StringReader(text ?? string.Empty), settings);

                return XDocument.Load(reader);
            }
            catch (XmlException failure)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"The GSDML file is not well-formed XML: {failure.Message}");
            }
        }

        /// <summary>Turns the bytes of an XML file into text in the encoding its declaration names.</summary>
        public static string Decode(byte[] bytes)
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

            try
            {
                using var reader = XmlReader.Create(new MemoryStream(bytes), settings);
                reader.MoveToContent();
                return XDocument.Load(reader.ReadSubtree()).ToString();
            }
            catch (XmlException failure)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"The GSDML file is not well-formed XML: {failure.Message}");
            }
        }

        public static IEnumerable<XElement> All(XContainer root, string localName)
        {
            return root.Descendants().Where(element => element.Name.LocalName == localName);
        }

        public static XElement? First(XContainer? root, string localName)
        {
            return root == null ? null : All(root, localName).FirstOrDefault();
        }

        public static IEnumerable<XElement> Children(XElement? parent, string localName)
        {
            return parent == null ? Enumerable.Empty<XElement>() : parent.Elements().Where(element => element.Name.LocalName == localName);
        }

        public static string Attribute(XElement? element, string name)
        {
            return element?.Attribute(name)?.Value ?? string.Empty;
        }

        public static int Number(XElement? element, string name, int fallback = 0)
        {
            return int.TryParse(Attribute(element, name), out var value) ? value : fallback;
        }
    }
}
