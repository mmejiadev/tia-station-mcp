using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>One <c>Module ... EndModule</c> block of a PROFIBUS GSD file.</summary>
    internal sealed class ProfibusModuleBlock
    {
        public ProfibusModuleBlock(string name, string configBytes)
        {
            Name = name;
            ConfigBytes = configBytes;
        }

        public string Name { get; }

        public string ConfigBytes { get; }

        /// <summary>The module reference number GSD revision 3 and later write on the line after <c>Module</c>.</summary>
        public string Reference { get; private set; } = string.Empty;

        public int ParameterLength { get; private set; }

        public List<KeyValuePair<int, string>> References { get; } = new List<KeyValuePair<int, string>>();

        public void Read(string line)
        {
            var keyword = ProfibusGsdKeyword.Parse(line);
            if (keyword == null)
            {
                Reference = Reference.Length == 0 ? line.Trim() : Reference;
                return;
            }

            if (keyword.IsIndexed("Ext_User_Prm_Data_Ref", out var offset))
            {
                References.Add(new KeyValuePair<int, string>(offset, keyword.Value.Trim()));
                return;
            }

            if (keyword.Is("Ext_Module_Prm_Data_Len") && int.TryParse(keyword.Value.Trim(), out var length))
            {
                ParameterLength = length;
            }
        }
    }
}
