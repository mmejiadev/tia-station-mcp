using System;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>The partner's data the job moves: which way, in which DB, how many DInt from its first byte.</summary>
    /// <remarks>
    /// From the V21 help. The partner's DB must have standard access: PUT and GET address it by number and byte, which an
    /// optimized block does not have. The user data an S7 job is guaranteed to move is 160 bytes when the partner is an
    /// S7-1200 and 880 when it is an S7-1500 ("Useful information about the instructions for S7 communication"); the
    /// smaller one is held here, 40 DInt, so what is generated works whichever CPU the partner is. DB numbers 1 to 59999
    /// exist on both families.
    /// </remarks>
    public sealed class PutGetArea
    {
        /// <summary>The most DInt one job moves: 160 bytes, guaranteed with any S7-1200 or S7-1500 partner.</summary>
        public const int MaximumValues = 40;

        /// <summary>The highest DB number both S7-1200 and S7-1500 take.</summary>
        public const int MaximumDbNumber = 59999;

        private const string PutWord = "put";
        private const string GetWord = "get";

        private PutGetArea(PutGetOperation operation, int dbNumber, int values)
        {
            Operation = operation;
            DbNumber = dbNumber;
            Values = values;
        }

        /// <summary>What the job does with the partner's DB.</summary>
        public PutGetOperation Operation { get; }

        /// <summary>The partner's DB number.</summary>
        public int DbNumber { get; }

        /// <summary>How many DInt the job moves, from the DB's byte 0.</summary>
        public int Values { get; }

        /// <summary>Describes the area.</summary>
        /// <param name="operation">What the job does with it.</param>
        /// <param name="dbNumber">The partner's DB number, 1 to <see cref="MaximumDbNumber"/>.</param>
        /// <param name="values">How many DInt, 1 to <see cref="MaximumValues"/>.</param>
        /// <returns>The area.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when a value is out of range.</exception>
        public static PutGetArea Create(PutGetOperation operation, int dbNumber, int values)
        {
            if (dbNumber < 1 || dbNumber > MaximumDbNumber)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"area.remoteDbNumber must be from 1 to {MaximumDbNumber}; got {dbNumber}");
            }

            if (values < 1 || values > MaximumValues)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"area.values must be from 1 to {MaximumValues} DInt, the 160 bytes one job is guaranteed to move with any S7-1200 or S7-1500; got {values}");
            }

            return new PutGetArea(operation, dbNumber, values);
        }

        /// <summary>Reads an operation as a caller writes it.</summary>
        /// <param name="text"><c>put</c> or <c>get</c>.</param>
        /// <returns>The operation.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> for anything else.</exception>
        public static PutGetOperation ParseOperation(string? text)
        {
            if (string.Equals(text, PutWord, StringComparison.Ordinal))
            {
                return PutGetOperation.Put;
            }

            if (string.Equals(text, GetWord, StringComparison.Ordinal))
            {
                return PutGetOperation.Get;
            }

            throw new PortalException(PortalErrorCode.InvalidParams, "area.operation must be 'put' (write the partner's DB) or 'get' (read it)");
        }
    }
}
