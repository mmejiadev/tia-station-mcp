using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>What a device description file says: who made the device, and its head modules and modules.</summary>
    public sealed class GsdDescription
    {
        /// <summary>Creates a description.</summary>
        /// <param name="source">The file and the device it describes.</param>
        /// <param name="accessPoints">The head modules (GSDML device access points; for PROFIBUS, the slave itself).</param>
        /// <param name="modules">The modules that can be plugged into it.</param>
        public GsdDescription(GsdSource source, IReadOnlyList<GsdItem> accessPoints, IReadOnlyList<GsdItem> modules)
        {
            Source = source;
            AccessPoints = accessPoints ?? new List<GsdItem>();
            Modules = modules ?? new List<GsdItem>();
        }

        /// <summary>The file and the device it describes.</summary>
        public GsdSource Source { get; }

        /// <summary>The head modules: what AddDevice adds.</summary>
        public IReadOnlyList<GsdItem> AccessPoints { get; }

        /// <summary>The modules: what PlugModule plugs into a head module.</summary>
        public IReadOnlyList<GsdItem> Modules { get; }
    }
}
