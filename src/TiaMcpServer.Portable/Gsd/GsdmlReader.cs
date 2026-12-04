using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// Reads a GSDML file: the vendor, the device, its head modules and modules, their I/O sizes, order numbers and
    /// parameter records, and the catalogue type identifier of each.
    /// </summary>
    /// <remarks>
    /// The text is untrusted (see <see cref="GsdXml"/>). Measured on TIA Portal V21, 2026-12-04, with the Universal Robots
    /// GSDML: a head module is <c>DeviceAccessPointItem</c> and its type identifier ends <c>/DAP/&lt;ID&gt;</c>; a module is
    /// <c>ModuleItem</c> and ends <c>/M/&lt;ID&gt;</c>. A size is null when it is not known from the file alone: a data type
    /// without a size, or a submodule chosen when the module is plugged (see <see cref="GsdmlSubmodules"/>).
    /// </remarks>
    public static class GsdmlReader
    {
        /// <summary>Reads the text of a GSDML file.</summary>
        /// <param name="fileName">Its file name: the catalogue type identifiers are built from it.</param>
        /// <param name="text">Its content.</param>
        /// <returns>What it describes.</returns>
        /// <exception cref="Siemens.PortalException"><see cref="Siemens.PortalErrorCode.InvalidParams"/> when it is not XML, or not a GSDML device profile.</exception>
        public static GsdDescription Read(string fileName, string text)
        {
            var document = GsdXml.Parse(text);
            RequireDeviceProfile(document, fileName);
            var texts = new GsdmlTexts(document);
            var parameters = new GsdmlParameters(document, texts);
            var submodules = new GsdmlSubmodules(document);
            var key = GsdFileName.CatalogKey(fileName);

            var accessPoints = GsdXml.All(document, "DeviceAccessPointItem").Select(item => ToItem(item, key + "/DAP/", texts, new GsdmlItemParts(parameters, submodules))).ToList();
            var modules = GsdXml.All(document, "ModuleItem").Select(item => ToItem(item, key + "/M/", texts, new GsdmlItemParts(parameters, submodules))).ToList();

            return new GsdDescription(SourceOf(document, fileName, texts), accessPoints, modules);
        }

        private static void RequireDeviceProfile(XDocument document, string fileName)
        {
            if (GsdXml.First(document, "DeviceIdentity") == null)
            {
                throw new Siemens.PortalException(
                    Siemens.PortalErrorCode.InvalidParams,
                    $"'{fileName}' is XML but not a GSDML device description: it has no DeviceIdentity");
            }
        }

        private static GsdSource SourceOf(XDocument document, string fileName, GsdmlTexts texts)
        {
            var identity = GsdXml.First(document, "DeviceIdentity");
            var family = GsdXml.First(document, "Family");
            var vendor = new GsdVendor(GsdXml.Attribute(GsdXml.First(identity, "VendorName"), "Value"), GsdXml.Attribute(identity, "VendorID"));
            var familyName = string.Join(" - ", new[] { GsdXml.Attribute(family, "MainFamily"), GsdXml.Attribute(family, "ProductFamily") }.Where(part => part.Length > 0));
            var device = new GsdDevice(GsdXml.Attribute(identity, "DeviceID"), familyName, texts.Of(GsdXml.First(identity, "InfoText")));

            return new GsdSource(System.IO.Path.GetFileName(fileName), GsdProtocol.Profinet, vendor, device);
        }

        private static GsdItem ToItem(XElement item, string typePrefix, GsdmlTexts texts, GsdmlItemParts parts)
        {
            var info = GsdXml.Children(item, "ModuleInfo").FirstOrDefault();
            var id = GsdXml.Attribute(item, "ID");
            var identity = new GsdItemIdentity(id, texts.NameOf(info), GsdXml.Attribute(GsdXml.First(info, "OrderNumber"), "Value"), typePrefix + id);
            var submodules = parts.Submodules.FixedOf(item);
            var records = parts.Submodules.WithParametersOf(item).SelectMany(parts.Parameters.Of).ToList();

            return new GsdItem(identity, Sum(submodules, "Input"), Sum(submodules, "Output"), records);
        }

        private static int? Sum(IReadOnlyList<XElement>? submodules, string direction)
        {
            if (submodules == null)
            {
                return null;
            }

            var sizes = submodules.Select(submodule => GsdmlDataSizes.Of(submodule, direction)).ToList();

            return sizes.Any(size => size == null) ? null : sizes.Sum(size => size!.Value);
        }
    }
}
