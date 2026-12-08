namespace TiaMcpServer.Communications
{
    /// <summary>Which way a Modbus TCP link moves holding registers, seen from the client.</summary>
    public enum ModbusDirection
    {
        /// <summary>The client reads the server's holding registers (function 3, MB_MODE 0).</summary>
        Read,

        /// <summary>The client writes the server's holding registers (function 6 or 16, MB_MODE 1).</summary>
        Write
    }
}
