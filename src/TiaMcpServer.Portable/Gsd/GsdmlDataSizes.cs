using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>The size of a submodule's input and output data, from its <c>IOData</c>.</summary>
    /// <remarks>
    /// The sizes are those of the GSDML specification's data types; <c>OctetString</c>, <c>VisibleString</c> and the other
    /// variable types carry their own <c>Length</c>. A type not in the table makes the size unknown rather than wrong.
    /// </remarks>
    internal static class GsdmlDataSizes
    {
        private static readonly Dictionary<string, int> Fixed = new Dictionary<string, int>
        {
            ["Boolean"] = 1, ["Integer8"] = 1, ["Unsigned8"] = 1, ["Integer16"] = 2, ["Unsigned16"] = 2,
            ["Integer32"] = 4, ["Unsigned32"] = 4, ["Float32"] = 4, ["Integer64"] = 8, ["Unsigned64"] = 8,
            ["Float64"] = 8, ["Date"] = 7, ["TimeOfDay with date indication"] = 6, ["TimeOfDay without date indication"] = 4,
            ["TimeDifference with date indication"] = 6, ["TimeDifference without date indication"] = 4,
            ["NetworkTime"] = 8, ["NetworkTimeDifference"] = 8, ["Unsigned8+Unsigned8"] = 2, ["Float32+Unsigned8"] = 5,
            ["Float32+Status8"] = 5, ["Unsigned16_S"] = 2, ["Integer16_S"] = 2, ["Unsigned8_S"] = 1, ["OctetString_S"] = 1,
            ["N2"] = 2, ["N4"] = 4, ["V2"] = 2, ["L2"] = 2, ["R2"] = 2, ["T2"] = 2, ["T4"] = 4, ["D2"] = 2, ["E2"] = 2, ["C4"] = 4,
            ["X2"] = 2, ["X4"] = 4, ["Unipolar2.16"] = 2
        };

        public static int? Of(XElement submodule, string direction)
        {
            var data = GsdXml.Children(GsdXml.First(submodule, "IOData"), direction).SelectMany(block => GsdXml.Children(block, "DataItem"));
            var total = 0;

            foreach (var item in data)
            {
                var size = SizeOf(item);
                if (size == null)
                {
                    return null;
                }

                total += size.Value;
            }

            return total;
        }

        private static int? SizeOf(XElement item)
        {
            var length = GsdXml.Number(item, "Length", -1);
            if (length >= 0)
            {
                return length;
            }

            return Fixed.TryGetValue(GsdXml.Attribute(item, "DataType"), out var size) ? size : null;
        }
    }
}
