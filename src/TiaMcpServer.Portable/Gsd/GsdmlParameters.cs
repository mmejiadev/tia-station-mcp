using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>The parameter records of a GSDML submodule, with the names and choices of each parameter.</summary>
    /// <remarks>
    /// A <c>ParameterRecordDataItem</c> is one record (<c>Index</c>, <c>Length</c>); each <c>Ref</c> inside it is one
    /// parameter at a byte and bit offset, whose named values live apart in <c>ValueList/ValueItem</c>, found through
    /// <c>ValueItemTarget</c>.
    /// </remarks>
    internal sealed class GsdmlParameters
    {
        private readonly GsdmlTexts _texts;
        private readonly Dictionary<string, XElement> _valueItems;

        public GsdmlParameters(XDocument document, GsdmlTexts texts)
        {
            _texts = texts;
            _valueItems = GsdXml.All(document, "ValueItem")
                .GroupBy(item => GsdXml.Attribute(item, "ID"))
                .ToDictionary(group => group.Key, group => group.First());
        }

        public IReadOnlyList<GsdParameterRecord> Of(XElement item)
        {
            return GsdXml.All(item, "ParameterRecordDataItem").Select(ToRecord).ToList();
        }

        private GsdParameterRecord ToRecord(XElement record)
        {
            var parameters = GsdXml.Children(record, "Ref").Select(ToParameter).ToList();

            return new GsdParameterRecord(GsdXml.Number(record, "Index"), GsdXml.Number(record, "Length"), _texts.NameOf(record), parameters);
        }

        private GsdParameter ToParameter(XElement reference)
        {
            var position = new GsdParameterPosition(
                GsdXml.Number(reference, "ByteOffset"),
                GsdXml.Number(reference, "BitOffset"),
                GsdXml.Number(reference, "BitLength"),
                GsdXml.Attribute(reference, "DataType"));
            var values = new GsdParameterValues(
                GsdXml.Attribute(reference, "DefaultValue"),
                GsdXml.Attribute(reference, "AllowedValues"),
                ChoicesOf(GsdXml.Attribute(reference, "ValueItemTarget")),
                IsChangeable(GsdXml.Attribute(reference, "Changeable")));

            return new GsdParameter(_texts.Of(reference), position, values);
        }

        /// <remarks>An xs:boolean: absent means changeable; anything but "true" or "1" is read as fixed, so a value the
        /// reader does not understand never lets a parameter be written.</remarks>
        private static bool IsChangeable(string value)
        {
            var trimmed = value.Trim();

            return trimmed.Length == 0 || trimmed == "true" || trimmed == "1";
        }

        private List<KeyValuePair<string, string>> ChoicesOf(string target)
        {
            if (!_valueItems.TryGetValue(target, out var item))
            {
                return new List<KeyValuePair<string, string>>();
            }

            return GsdXml.All(item, "Assign")
                .Select(assign => new KeyValuePair<string, string>(GsdXml.Attribute(assign, "Content"), _texts.Of(assign)))
                .ToList();
        }
    }
}
