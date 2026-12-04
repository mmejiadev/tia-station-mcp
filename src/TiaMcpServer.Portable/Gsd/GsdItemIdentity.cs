namespace TiaMcpServer.Gsd
{
    /// <summary>The names of a head module or module of a device description.</summary>
    public sealed class GsdItemIdentity
    {
        /// <summary>Creates an identity.</summary>
        /// <param name="id">The identifier the file gives it.</param>
        /// <param name="name">Its name in the file's primary language.</param>
        /// <param name="orderNumber">Its order number, empty when the file gives none.</param>
        /// <param name="typeIdentifier">What AddDevice or PlugModule takes for it, e.g. <c>GSD:GSDML-V2.31-UR-UR-20160505.XML/M/ID_Mod_11</c>.</param>
        public GsdItemIdentity(string id, string name, string orderNumber, string typeIdentifier)
        {
            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            OrderNumber = orderNumber ?? string.Empty;
            TypeIdentifier = typeIdentifier ?? string.Empty;
        }

        /// <summary>The identifier the file gives it.</summary>
        public string Id { get; }

        /// <summary>Its name in the file's primary language.</summary>
        public string Name { get; }

        /// <summary>Its order number, empty when the file gives none.</summary>
        public string OrderNumber { get; }

        /// <summary>What AddDevice or PlugModule takes for it.</summary>
        public string TypeIdentifier { get; }
    }
}
