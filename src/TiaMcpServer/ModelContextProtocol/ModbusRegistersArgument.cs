using System.ComponentModel;
using System.Text.Json.Serialization;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>The registers of a Modbus TCP link as a caller writes them in <c>GenerateModbusLink</c>: unchecked until it becomes a <c>ModbusRegisters</c>.</summary>
    public sealed class ModbusRegistersArgument
    {
        /// <summary>Creates the argument; System.Text.Json calls this when it reads the caller's object.</summary>
        /// <param name="direction"><c>read</c> or <c>write</c>, seen from the client.</param>
        /// <param name="firstRegister">The first holding register, counted from 0 (40001).</param>
        /// <param name="count">How many registers each request moves.</param>
        [JsonConstructor]
        public ModbusRegistersArgument(string? direction, int firstRegister, int count)
        {
            Direction = direction;
            FirstRegister = firstRegister;
            Count = count;
        }

        /// <summary><c>read</c> or <c>write</c>, seen from the client.</summary>
        [Description("'write': the client writes the server's holding registers; 'read': it reads them")]
        public string? Direction { get; }

        /// <summary>The first holding register, counted from 0 (40001).</summary>
        [Description("The first holding register, counted from 0: 0 is 40001, 10 is 40011. Up to 9998 (49999)")]
        public int FirstRegister { get; }

        /// <summary>How many registers each request moves.</summary>
        [Description("How many 16-bit registers each request moves: 1 to 125 to read, 1 to 123 to write")]
        public int Count { get; }
    }
}
