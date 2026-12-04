using System.Collections.Generic;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>One walk through the logical lines of a PROFIBUS GSD file, collecting what <see cref="ProfibusGsdReader"/> returns.</summary>
    internal sealed class ProfibusGsdParser
    {
        private readonly IReadOnlyList<string> _lines;
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new Dictionary<string, Dictionary<string, string>>();
        private readonly Dictionary<string, ProfibusParameterDefinition> _definitions = new Dictionary<string, ProfibusParameterDefinition>();
        private int _position;

        public ProfibusGsdParser(IReadOnlyList<string> lines)
        {
            _lines = lines;
        }

        public Dictionary<string, string> Header { get; } = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);

        public List<KeyValuePair<int, string>> DeviceReferences { get; } = new List<KeyValuePair<int, string>>();

        public List<ProfibusModuleBlock> Modules { get; } = new List<ProfibusModuleBlock>();

        public void Parse()
        {
            while (_position < _lines.Count)
            {
                var keyword = ProfibusGsdKeyword.Parse(_lines[_position++]);
                if (keyword != null)
                {
                    Dispatch(keyword);
                }
            }
        }

        public IReadOnlyList<GsdParameter> ParametersOf(IEnumerable<KeyValuePair<int, string>> references)
        {
            return references
                .Where(reference => _definitions.ContainsKey(reference.Value))
                .Select(reference => ToParameter(reference.Key, _definitions[reference.Value]))
                .ToList();
        }

        private void Dispatch(ProfibusGsdKeyword keyword)
        {
            if (keyword.Is("PrmText"))
            {
                ReadTexts(keyword.Value.Trim());
                return;
            }

            if (keyword.Is("ExtUserPrmData"))
            {
                ReadDefinition(keyword.Value);
                return;
            }

            if (keyword.Is("Module"))
            {
                Modules.Add(ReadModule(keyword.Value));
                return;
            }

            ReadHeaderOrReference(keyword);
        }

        private void ReadHeaderOrReference(ProfibusGsdKeyword keyword)
        {
            if (keyword.IsIndexed("Ext_User_Prm_Data_Ref", out var offset))
            {
                DeviceReferences.Add(new KeyValuePair<int, string>(offset, keyword.Value.Trim()));
                return;
            }

            if (!Header.ContainsKey(keyword.Key))
            {
                Header[keyword.Key] = keyword.Text;
            }
        }

        private void ReadTexts(string reference)
        {
            var texts = new Dictionary<string, string>();

            foreach (var line in Block("EndPrmText"))
            {
                var keyword = ProfibusGsdKeyword.Parse(line);
                if (keyword != null && keyword.IsIndexed("Text", out var value))
                {
                    texts[value.ToString(System.Globalization.CultureInfo.InvariantCulture)] = keyword.Text;
                }
            }

            _texts[reference] = texts;
        }

        private void ReadDefinition(string value)
        {
            var quote = value.IndexOf('"');
            var reference = (quote < 0 ? value : value.Substring(0, quote)).Trim();
            var definition = new ProfibusParameterDefinition(reference, quote < 0 ? string.Empty : value.Substring(quote).Trim().Trim('"'));
            var block = Block("EndExtUserPrmData");

            if (block.Count > 0)
            {
                definition.ReadTypeLine(block[0]);
            }

            definition.TextReference = block.Select(ProfibusGsdKeyword.Parse).FirstOrDefault(keyword => keyword != null && keyword.Is("Prm_Text_Ref"))?.Value.Trim() ?? string.Empty;
            _definitions[reference] = definition;
        }

        private ProfibusModuleBlock ReadModule(string value)
        {
            var close = value.IndexOf('"', 1);
            var module = new ProfibusModuleBlock(
                close < 0 ? value.Trim('"') : value.Substring(1, close - 1),
                close < 0 ? string.Empty : value.Substring(close + 1).Trim());

            foreach (var line in Block("EndModule"))
            {
                module.Read(line);
            }

            return module;
        }

        private List<string> Block(string end)
        {
            var block = new List<string>();

            while (_position < _lines.Count && !string.Equals(_lines[_position].Trim(), end, System.StringComparison.OrdinalIgnoreCase))
            {
                block.Add(_lines[_position++]);
            }

            _position++;
            return block;
        }

        private GsdParameter ToParameter(int byteOffset, ProfibusParameterDefinition definition)
        {
            var position = new GsdParameterPosition(byteOffset, definition.BitOffset, definition.BitLength, definition.DataType);
            var choices = _texts.TryGetValue(definition.TextReference, out var texts) ? texts.ToList() : new List<KeyValuePair<string, string>>();

            return new GsdParameter(definition.Name, position, new GsdParameterValues(definition.DefaultValue, definition.AllowedValues, choices, true));
        }
    }
}
