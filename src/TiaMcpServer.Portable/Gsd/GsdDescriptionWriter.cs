using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>Writes what a device description says as the JSON the GSD tools return.</summary>
    /// <remarks>
    /// A summary for a search, so fifty files fit in an answer; the head modules and modules for one file, without their
    /// parameters; and one item with every parameter, its position and its named values. A SINAMICS GSDML has hundreds of
    /// modules, which is why parameters are given per item and the module list is capped.
    /// </remarks>
    public static class GsdDescriptionWriter
    {
        /// <summary>The most modules one answer lists.</summary>
        public const int MaximumModules = 300;

        private const string ProfibusIdentifierNote = "The catalogue type identifier of a PROFIBUS GSD slave is not built here (not measured): find it with FindCatalogEntries and the model name.";

        /// <summary>Describes a file in a few lines.</summary>
        /// <param name="found">The file.</param>
        /// <param name="state">Whether it is in TIA Portal's catalogue.</param>
        /// <returns>The summary.</returns>
        public static JsonObject Summary(GsdFound found, GsdInstallState state)
        {
            if (found == null)
            {
                throw new ArgumentNullException(nameof(found));
            }

            var source = found.Description.Source;

            return new JsonObject
            {
                ["file"] = source.FileName,
                ["path"] = found.Path,
                ["protocol"] = source.Protocol.ToString(),
                ["vendor"] = source.Vendor.Name,
                ["vendorId"] = source.Vendor.Id,
                ["deviceId"] = source.Device.Id,
                ["family"] = source.Device.Family,
                ["description"] = source.Device.Description,
                ["version"] = source.VersionStamp,
                ["installState"] = state.ToString(),
                ["headModules"] = new JsonArray(found.Description.AccessPoints.Select(Identity).ToArray<JsonNode?>()),
                ["moduleCount"] = found.Description.Modules.Count
            };
        }

        /// <summary>Describes a file with its head modules and modules, without their parameters.</summary>
        /// <param name="found">The file.</param>
        /// <param name="state">Whether it is in TIA Portal's catalogue.</param>
        /// <returns>The description.</returns>
        public static JsonObject Detail(GsdFound found, GsdInstallState state)
        {
            var detail = Summary(found, state);
            var modules = found.Description.Modules;

            detail["headModules"] = new JsonArray(found.Description.AccessPoints.Select(ItemWithoutParameters).ToArray<JsonNode?>());
            detail["modules"] = new JsonArray(modules.Take(MaximumModules).Select(ItemWithoutParameters).ToArray<JsonNode?>());
            detail["modulesListed"] = Math.Min(modules.Count, MaximumModules);
            AddProfibusNote(detail, found);

            return detail;
        }

        /// <summary>Describes one head module or module with every parameter record.</summary>
        /// <param name="found">The file.</param>
        /// <param name="itemId">The item's identifier, as <see cref="Detail"/> lists it.</param>
        /// <returns>The item.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.NotFound"/> when the file has no such item.</exception>
        public static JsonObject Item(GsdFound found, string itemId)
        {
            var item = Find(found, itemId);
            var described = ItemWithoutParameters(item);

            described["parameterRecords"] = new JsonArray(item.ParameterRecords.Select(Record).ToArray<JsonNode?>());

            return described;
        }

        /// <summary>Finds one head module or module of a file by its identifier.</summary>
        /// <param name="found">The file.</param>
        /// <param name="itemId">The identifier.</param>
        /// <returns>The item.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.NotFound"/> when there is none.</exception>
        public static GsdItem Find(GsdFound found, string itemId)
        {
            if (found == null)
            {
                throw new ArgumentNullException(nameof(found));
            }

            var items = found.Description.AccessPoints.Concat(found.Description.Modules).ToList();

            return items.FirstOrDefault(item => string.Equals(item.Identity.Id, itemId?.Trim(), StringComparison.Ordinal))
                ?? throw new PortalException(PortalErrorCode.NotFound, $"'{found.Description.Source.FileName}' has no head module or module '{itemId}'. Take the id from GetGsdFile.");
        }

        private static void AddProfibusNote(JsonObject detail, GsdFound found)
        {
            if (found.Description.Source.Protocol == GsdProtocol.Profibus)
            {
                detail["note"] = ProfibusIdentifierNote;
            }
        }

        private static JsonObject Identity(GsdItem item)
        {
            return new JsonObject
            {
                ["id"] = item.Identity.Id,
                ["name"] = item.Identity.Name,
                ["orderNumber"] = item.Identity.OrderNumber,
                ["typeIdentifier"] = item.Identity.TypeIdentifier
            };
        }

        private static JsonObject ItemWithoutParameters(GsdItem item)
        {
            var described = Identity(item);
            described["inputBytes"] = item.InputBytes;
            described["outputBytes"] = item.OutputBytes;
            described["parameterRecordCount"] = item.ParameterRecords.Count;

            return described;
        }

        private static JsonObject Record(GsdParameterRecord record)
        {
            return new JsonObject
            {
                ["index"] = record.Index,
                ["length"] = record.Length,
                ["name"] = record.Name,
                ["parameters"] = new JsonArray(record.Parameters.Select(Parameter).ToArray<JsonNode?>())
            };
        }

        private static JsonObject Parameter(GsdParameter parameter)
        {
            return new JsonObject
            {
                ["name"] = parameter.Name,
                ["byteOffset"] = parameter.Position.ByteOffset,
                ["bitOffset"] = parameter.Position.BitOffset,
                ["bitLength"] = parameter.Position.BitLength,
                ["dataType"] = parameter.Position.DataType,
                ["default"] = parameter.Values.DefaultValue,
                ["allowed"] = parameter.Values.AllowedValues,
                ["changeable"] = parameter.Values.IsChangeable,
                ["choices"] = Choices(parameter.Values.Choices)
            };
        }

        private static JsonObject Choices(IReadOnlyList<KeyValuePair<string, string>> choices)
        {
            var described = new JsonObject();
            foreach (var choice in choices.Where(choice => !described.ContainsKey(choice.Key)))
            {
                described[choice.Key] = choice.Value;
            }

            return described;
        }
    }
}
