using System.Collections.Generic;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// Reads a PROFIBUS GSD file: the vendor, the slave, its modules with their input and output sizes, and the parameters
    /// of the slave and of each module.
    /// </summary>
    /// <remarks>
    /// The text is untrusted and read as keywords only; nothing in it is executed or followed. The catalogue type identifier of
    /// a PROFIBUS GSD slave has not been measured on TIA Portal V21, so items carry none: find it with FindCatalogEntries.
    /// The slave's own parameters are one record, index 0, its user parameter data.
    /// </remarks>
    public static class ProfibusGsdReader
    {
        /// <summary>Reads the text of a PROFIBUS GSD file.</summary>
        /// <param name="fileName">Its file name.</param>
        /// <param name="text">Its content.</param>
        /// <returns>What it describes.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when it names no slave.</exception>
        public static GsdDescription Read(string fileName, string text)
        {
            var parser = new ProfibusGsdParser(ProfibusGsdLines.Split(text));
            parser.Parse();
            RequireSlave(parser, fileName);

            var slave = new GsdItem(
                new GsdItemIdentity(Value(parser, "Ident_Number"), Value(parser, "Model_Name"), OrderNumberOf(parser), string.Empty),
                null,
                null,
                Records(parser, parser.DeviceReferences, MaximumLength(parser)));
            var modules = parser.Modules.Select(module => ToModule(parser, module)).ToList();

            return new GsdDescription(SourceOf(parser, fileName), new List<GsdItem> { slave }, modules);
        }

        private static void RequireSlave(ProfibusGsdParser parser, string fileName)
        {
            if (Value(parser, "Vendor_Name").Length == 0 || Value(parser, "Ident_Number").Length == 0)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{fileName}' is not a PROFIBUS GSD file: it has no Vendor_Name or Ident_Number");
            }
        }

        private static GsdSource SourceOf(ProfibusGsdParser parser, string fileName)
        {
            var device = new GsdDevice(Value(parser, "Ident_Number"), Value(parser, "Model_Name"), Value(parser, "Info_Text"));

            return new GsdSource(System.IO.Path.GetFileName(fileName), GsdProtocol.Profibus, new GsdVendor(Value(parser, "Vendor_Name"), string.Empty), device);
        }

        private static GsdItem ToModule(ProfibusGsdParser parser, ProfibusModuleBlock module)
        {
            var (input, output) = ProfibusConfigBytes.Decode(module.ConfigBytes);

            return new GsdItem(new GsdItemIdentity(module.Reference, module.Name, string.Empty, string.Empty), input, output, Records(parser, module.References, module.ParameterLength));
        }

        private static List<GsdParameterRecord> Records(ProfibusGsdParser parser, IEnumerable<KeyValuePair<int, string>> references, int length)
        {
            var parameters = parser.ParametersOf(references);

            return parameters.Count == 0 ? new List<GsdParameterRecord>() : new List<GsdParameterRecord> { new GsdParameterRecord(0, length, "User parameters", parameters) };
        }

        private static string OrderNumberOf(ProfibusGsdParser parser)
        {
            var order = Value(parser, "Order_Number");

            return order.Length > 0 ? order : Value(parser, "OrderNumber");
        }

        private static int MaximumLength(ProfibusGsdParser parser)
        {
            return int.TryParse(Value(parser, "User_Prm_Data_Len"), out var length) || int.TryParse(Value(parser, "Max_User_Prm_Data_Len"), out length) ? length : 0;
        }

        private static string Value(ProfibusGsdParser parser, string key)
        {
            return parser.Header.TryGetValue(key, out var value) ? value.Trim() : string.Empty;
        }
    }
}
