using System;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>The holding registers a Modbus TCP link moves: which way, from which register, how many.</summary>
    /// <remarks>
    /// From the V21 help on MB_CLIENT: MB_MODE 0 with an address from 40001 to 49999 reads 1 to 125 holding registers;
    /// MB_MODE 1 writes 1 to 123 (one with function 6, more with function 16). Registers are counted here from 0, as the
    /// server's array counts them: register 0 is 40001. The extended range from 400001 is left out, so every address
    /// written fits the form every MB_CLIENT version takes.
    /// </remarks>
    public sealed class ModbusRegisters
    {
        /// <summary>The address MB_CLIENT gives holding register 0.</summary>
        public const int FirstHoldingRegisterAddress = 40001;

        /// <summary>The last register this range reaches: 49999 is register 9998.</summary>
        public const int LastRegister = 9998;

        /// <summary>The most registers one request reads (function 3).</summary>
        public const int MaximumRead = 125;

        /// <summary>The most registers one request writes (function 16).</summary>
        public const int MaximumWrite = 123;

        // MB_MODE values in the V21 help: 0 reads holding registers (function 3), 1 writes them (functions 6 and 16).
        private const int ReadMode = 0;
        private const int WriteMode = 1;

        private const string ReadWord = "read";
        private const string WriteWord = "write";

        private ModbusRegisters(ModbusDirection direction, int first, int count)
        {
            Direction = direction;
            First = first;
            Count = count;
            Mode = ModeFor(direction);
        }

        /// <summary>Which way the registers move, seen from the client.</summary>
        public ModbusDirection Direction { get; }

        /// <summary>The first register, counted from 0 (40001).</summary>
        public int First { get; }

        /// <summary>How many registers each request moves.</summary>
        public int Count { get; }

        /// <summary>The address MB_CLIENT's MB_DATA_ADDR takes, e.g. 40011 for register 10.</summary>
        public int DataAddress => FirstHoldingRegisterAddress + First;

        /// <summary>The MB_MODE that moves the registers this way.</summary>
        public int Mode { get; }

        /// <summary>How many registers the server must hold so that the last one moved exists.</summary>
        public int ServerRegisterCount => First + Count;

        /// <summary>Describes the registers.</summary>
        /// <param name="direction">Which way they move.</param>
        /// <param name="first">The first register, counted from 0 (40001), up to <see cref="LastRegister"/>.</param>
        /// <param name="count">How many: 1 to <see cref="MaximumRead"/> to read, 1 to <see cref="MaximumWrite"/> to write.</param>
        /// <returns>The registers.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when the range is not one MB_CLIENT takes.</exception>
        public static ModbusRegisters Create(ModbusDirection direction, int first, int count)
        {
            var maximum = MaximumFor(direction);

            if (count < 1 || count > maximum)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"registers.count must be from 1 to {maximum} to {Describe(direction)}; got {count}");
            }

            if (first < 0 || first > LastRegister - count + 1)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"registers.firstRegister must be from 0 (40001) to {LastRegister - count + 1}, so that {count} register(s) end by 49999; got {first}");
            }

            return new ModbusRegisters(direction, first, count);
        }

        /// <summary>Reads a direction as a caller writes it.</summary>
        /// <param name="text"><c>read</c> or <c>write</c>.</param>
        /// <returns>The direction.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> for anything else.</exception>
        public static ModbusDirection ParseDirection(string? text)
        {
            if (string.Equals(text, ReadWord, StringComparison.Ordinal))
            {
                return ModbusDirection.Read;
            }

            if (string.Equals(text, WriteWord, StringComparison.Ordinal))
            {
                return ModbusDirection.Write;
            }

            throw new PortalException(PortalErrorCode.InvalidParams, "registers.direction must be 'read' (the client reads the server's registers) or 'write'");
        }

        private static int ModeFor(ModbusDirection direction)
        {
            return direction switch
            {
                ModbusDirection.Read => ReadMode,
                ModbusDirection.Write => WriteMode,
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }

        private static int MaximumFor(ModbusDirection direction)
        {
            return direction switch
            {
                ModbusDirection.Read => MaximumRead,
                ModbusDirection.Write => MaximumWrite,
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }

        private static string Describe(ModbusDirection direction)
        {
            return direction switch
            {
                ModbusDirection.Read => ReadWord,
                ModbusDirection.Write => WriteWord,
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised Modbus direction: {direction}")
            };
        }
    }
}
