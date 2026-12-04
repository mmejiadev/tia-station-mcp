namespace TiaMcpServer.Gsd
{
    /// <summary>The fieldbus a device description file describes.</summary>
    public enum GsdProtocol
    {
        /// <summary>PROFINET IO: a GSDML file, XML.</summary>
        Profinet,

        /// <summary>PROFIBUS DP: a GSD file, keyword text.</summary>
        Profibus
    }
}
