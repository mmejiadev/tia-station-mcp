namespace TiaMcpServer.Gsd
{
    /// <summary>What a GSDML item is read with: its parameter records and its submodules.</summary>
    internal sealed class GsdmlItemParts
    {
        public GsdmlItemParts(GsdmlParameters parameters, GsdmlSubmodules submodules)
        {
            Parameters = parameters;
            Submodules = submodules;
        }

        public GsdmlParameters Parameters { get; }

        public GsdmlSubmodules Submodules { get; }
    }
}
