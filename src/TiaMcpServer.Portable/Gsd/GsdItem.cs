using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>One device access point (head module) or module a device description offers.</summary>
    public sealed class GsdItem
    {
        /// <summary>Creates an item.</summary>
        /// <param name="identity">Its identifier, names and catalogue type identifier.</param>
        /// <param name="inputBytes">The input bytes it sends to the controller; <c>null</c> when a data type's size is not known here.</param>
        /// <param name="outputBytes">The output bytes it receives; <c>null</c> when not known here.</param>
        /// <param name="parameterRecords">Its parameter records, in the file's order.</param>
        public GsdItem(GsdItemIdentity identity, int? inputBytes, int? outputBytes, IReadOnlyList<GsdParameterRecord> parameterRecords)
        {
            Identity = identity;
            InputBytes = inputBytes;
            OutputBytes = outputBytes;
            ParameterRecords = parameterRecords ?? new List<GsdParameterRecord>();
        }

        /// <summary>Its identifier, names and catalogue type identifier.</summary>
        public GsdItemIdentity Identity { get; }

        /// <summary>The input bytes it sends to the controller; <c>null</c> when a data type's size is not known here.</summary>
        public int? InputBytes { get; }

        /// <summary>The output bytes it receives; <c>null</c> when not known here.</summary>
        public int? OutputBytes { get; }

        /// <summary>Its parameter records, in the file's order.</summary>
        public IReadOnlyList<GsdParameterRecord> ParameterRecords { get; }
    }
}
