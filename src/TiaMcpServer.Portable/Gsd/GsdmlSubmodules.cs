using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>The submodules a GSDML head module or module is built from.</summary>
    /// <remarks>
    /// A module either holds its submodules (<c>VirtualSubmoduleItem</c>) or points at shared ones in
    /// <c>SubmoduleList</c> through <c>UseableSubmodules/SubmoduleItemRef</c>. A reference with <c>FixedInSubslots</c> is always
    /// there; one without is a choice (SINAMICS: one of several telegrams in the same subslot), so the module's size is not
    /// known until it is plugged. Seen in TIA Portal V21's own files, e.g. <c>IDM_DRVPOSB</c> of the SINAMICS S200 GSDML.
    /// </remarks>
    internal sealed class GsdmlSubmodules
    {
        private readonly Dictionary<string, XElement> _shared;

        public GsdmlSubmodules(XDocument document)
        {
            _shared = GsdXml.All(document, "SubmoduleItem")
                .GroupBy(item => GsdXml.Attribute(item, "ID"))
                .ToDictionary(group => group.Key, group => group.First());
        }

        /// <summary>The submodules always present in the item, or null when some depend on what is plugged.</summary>
        public IReadOnlyList<XElement>? FixedOf(XElement item)
        {
            var references = GsdXml.All(item, "SubmoduleItemRef").ToList();
            if (references.Any(reference => !IsFixed(reference) || !_shared.ContainsKey(GsdXml.Attribute(reference, "SubmoduleItemTarget"))))
            {
                return null;
            }

            return GsdXml.All(item, "VirtualSubmoduleItem")
                .Concat(references.Select(reference => _shared[GsdXml.Attribute(reference, "SubmoduleItemTarget")]))
                .ToList();
        }

        /// <summary>The submodules whose parameters are certain to apply: those held, and the fixed shared ones.</summary>
        public IReadOnlyList<XElement> WithParametersOf(XElement item)
        {
            var fixedShared = GsdXml.All(item, "SubmoduleItemRef")
                .Where(IsFixed)
                .Select(reference => GsdXml.Attribute(reference, "SubmoduleItemTarget"))
                .Where(_shared.ContainsKey)
                .Select(target => _shared[target]);

            return new[] { item }.Concat(fixedShared).ToList();
        }

        private static bool IsFixed(XElement reference)
        {
            return GsdXml.Attribute(reference, "FixedInSubslots").Trim().Length > 0;
        }
    }
}
