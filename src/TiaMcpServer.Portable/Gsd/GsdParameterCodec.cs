using System;
using System.Collections.Generic;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// Turns a parameter record's bytes into named values and named values back into bytes, by the device description.
    /// </summary>
    /// <remarks>
    /// Openness gives a GSD device item's parameters only as bytes (<c>GsdDeviceItem.GetPrmData(dsNumber, offset,
    /// length)</c> and <c>SetPrmData</c>); what each byte means is in the device description, which this class reads. Integers
    /// are big-endian, as PROFINET and PROFIBUS send them; a bit's offset counts from the least significant bit of the byte at
    /// its byte offset. Every change is checked against the parameter's allowed values and whether it may be changed at all,
    /// and the record is returned whole, every byte not named left as it was.
    /// </remarks>
    public static class GsdParameterCodec
    {
        /// <summary>Reads every parameter of a record from its bytes.</summary>
        /// <param name="record">The record, from the device description.</param>
        /// <param name="bytes">The record's bytes, from the device.</param>
        /// <returns>One reading per parameter, in the file's order.</returns>
        public static IReadOnlyList<GsdParameterReading> Decode(GsdParameterRecord record, IReadOnlyList<byte> bytes)
        {
            if (record == null || bytes == null)
            {
                throw new ArgumentNullException(record == null ? nameof(record) : nameof(bytes));
            }

            return record.Parameters.Select(parameter => Read(parameter, bytes)).ToList();
        }

        /// <summary>Writes named values into a copy of a record's bytes.</summary>
        /// <param name="record">The record, from the device description.</param>
        /// <param name="bytes">The record's current bytes.</param>
        /// <param name="changes">Parameter name to new value: a number, or the text of a named value.</param>
        /// <returns>The whole record with the changes in it.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> for an unknown parameter, a value not allowed, or a type not encoded here; <see cref="PortalErrorCode.InvalidState"/> for a parameter the file marks fixed.</exception>
        public static byte[] Encode(GsdParameterRecord record, IReadOnlyList<byte> bytes, IReadOnlyDictionary<string, string> changes)
        {
            if (record == null || bytes == null || changes == null)
            {
                throw new ArgumentNullException(record == null ? nameof(record) : bytes == null ? nameof(bytes) : nameof(changes));
            }

            var result = bytes.ToArray();

            foreach (var change in changes)
            {
                var parameter = Find(record, change.Key);
                var width = RequireWidth(parameter);
                var value = RequireAllowed(parameter, ValueOf(parameter, change.Value), width);
                Write(result, parameter.Position, width, value);
            }

            return result;
        }

        private static GsdParameterReading Read(GsdParameter parameter, IReadOnlyList<byte> bytes)
        {
            var width = GsdParameterWidth.Of(parameter.Position);
            var span = width == null ? -1 : SpanOf(parameter.Position, width.Value.Bits);
            if (width == null || parameter.Position.ByteOffset + span > bytes.Count)
            {
                return new GsdParameterReading(parameter, null, string.Empty);
            }

            var value = Extract(bytes, parameter.Position, width.Value);
            var text = parameter.Values.Choices.FirstOrDefault(choice => GsdAllowedValues.TryNumber(choice.Key, out var named) && named == value).Value;

            return new GsdParameterReading(parameter, value, text ?? string.Empty);
        }

        private static GsdParameter Find(GsdParameterRecord record, string name)
        {
            var parameter = record.Parameters.FirstOrDefault(candidate => string.Equals(candidate.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));

            return parameter ?? throw new PortalException(
                PortalErrorCode.InvalidParams,
                $"Record {record.Index} has no parameter '{name}'. It has: {string.Join(", ", record.Parameters.Select(candidate => candidate.Name))}");
        }

        private static (int Bits, bool Signed) RequireWidth(GsdParameter parameter)
        {
            if (!parameter.Values.IsChangeable)
            {
                throw new PortalException(PortalErrorCode.InvalidState, $"'{parameter.Name}' is fixed by the device description and cannot be changed");
            }

            return GsdParameterWidth.Of(parameter.Position) ?? throw new PortalException(
                PortalErrorCode.InvalidParams,
                $"'{parameter.Name}' is a {parameter.Position.DataType}, which this server does not encode; set it in TIA Portal");
        }

        private static long ValueOf(GsdParameter parameter, string given)
        {
            var choice = parameter.Values.Choices.FirstOrDefault(candidate => string.Equals(candidate.Value, given?.Trim(), StringComparison.OrdinalIgnoreCase));
            var text = choice.Key ?? given;

            if (!GsdAllowedValues.TryNumber(text, out var value))
            {
                var named = string.Join(", ", parameter.Values.Choices.Select(candidate => $"{candidate.Key} = {candidate.Value}"));
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{given}' is not a number or a named value of '{parameter.Name}'{(named.Length > 0 ? ": " + named : string.Empty)}");
            }

            return value;
        }

        private static long RequireAllowed(GsdParameter parameter, long value, (int Bits, bool Signed) width)
        {
            var low = width.Signed ? -(1L << (width.Bits - 1)) : 0;
            var high = width.Signed ? (1L << (width.Bits - 1)) - 1 : (1L << width.Bits) - 1;

            if (value < low || value > high || !GsdAllowedValues.Allows(parameter.Values.AllowedValues, value))
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{value} is not allowed for '{parameter.Name}' ({parameter.Position.DataType}, allowed: {(parameter.Values.AllowedValues.Length > 0 ? parameter.Values.AllowedValues : $"{low}..{high}")})");
            }

            return value;
        }

        private static int SpanOf(GsdParameterPosition position, int bits)
        {
            return (position.BitOffset + bits + 7) / 8;
        }

        private static long Extract(IReadOnlyList<byte> bytes, GsdParameterPosition position, (int Bits, bool Signed) width)
        {
            var span = SpanOf(position, width.Bits);
            ulong raw = 0;
            for (var index = 0; index < span; index++)
            {
                raw = (raw << 8) | bytes[position.ByteOffset + index];
            }

            var value = (long)((raw >> position.BitOffset) & Mask(width.Bits));

            return width.Signed && (value & (1L << (width.Bits - 1))) != 0 ? value - (1L << width.Bits) : value;
        }

        private static void Write(byte[] bytes, GsdParameterPosition position, (int Bits, bool Signed) width, long value)
        {
            var span = SpanOf(position, width.Bits);
            if (position.ByteOffset + span > bytes.Length)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"The record is {bytes.Length} bytes, too short for a parameter at byte {position.ByteOffset}");
            }

            ulong raw = 0;
            for (var index = 0; index < span; index++)
            {
                raw = (raw << 8) | bytes[position.ByteOffset + index];
            }

            var mask = Mask(width.Bits) << position.BitOffset;
            raw = (raw & ~mask) | (((ulong)value << position.BitOffset) & mask);
            for (var index = span - 1; index >= 0; index--, raw >>= 8)
            {
                bytes[position.ByteOffset + index] = (byte)(raw & 0xFF);
            }
        }

        private static ulong Mask(int bits)
        {
            return bits >= 64 ? ulong.MaxValue : (1UL << bits) - 1;
        }
    }
}
