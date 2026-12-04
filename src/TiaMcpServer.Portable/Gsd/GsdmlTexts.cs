using System.Collections.Generic;
using System.Xml.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>The texts of a GSDML file in its primary language, by text ID.</summary>
    /// <remarks>
    /// Names and descriptions are not written where they are used but referred to by <c>TextId</c> and listed once in
    /// <c>ExternalTextList/PrimaryLanguage</c>. A text ID the list lacks is shown as the ID itself, so nothing disappears.
    /// </remarks>
    internal sealed class GsdmlTexts
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        public GsdmlTexts(XDocument document)
        {
            var primary = GsdXml.First(document, "PrimaryLanguage");

            foreach (var text in GsdXml.Children(primary, "Text"))
            {
                _texts[GsdXml.Attribute(text, "TextId")] = GsdXml.Attribute(text, "Value");
            }
        }

        public string Of(XElement? element)
        {
            var id = GsdXml.Attribute(element, "TextId");

            return id.Length == 0 ? string.Empty : _texts.TryGetValue(id, out var text) ? text : id;
        }

        public string NameOf(XElement? parent)
        {
            return Of(GsdXml.First(parent, "Name"));
        }
    }
}
