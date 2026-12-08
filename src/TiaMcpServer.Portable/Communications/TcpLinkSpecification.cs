using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>
    /// A TCP link between two PLCs, described once for both ends: one sends with TSEND_C, the other receives with TRCV_C.
    /// </summary>
    /// <remarks>
    /// Both ends come from this one description, so the address and port each end names for its partner are the ones the
    /// partner really has. Set by hand, that mirror is where a link breaks: each end names the other's address and port,
    /// and a slip in any of the four leaves two PLCs that compile, download and never exchange a byte.
    /// </remarks>
    public sealed class TcpLinkSpecification
    {
        /// <summary>The most DInt values one message carries: 8192 bytes, TSEND_C's limit on an S7-1200 (V21 help).</summary>
        public const int MaximumValues = 2048;

        private TcpLinkSpecification(CommunicationName name, TcpLinkEnd active, TcpLinkEnd passive, int values)
        {
            Name = name;
            Active = active;
            Passive = passive;
            Values = values;
        }

        /// <summary>The name the blocks are built from.</summary>
        public CommunicationName Name { get; }

        /// <summary>The end that establishes the connection and sends.</summary>
        public TcpLinkEnd Active { get; }

        /// <summary>The end that waits for it and receives.</summary>
        public TcpLinkEnd Passive { get; }

        /// <summary>How many DInt values each message carries.</summary>
        public int Values { get; }

        /// <summary>Describes a link.</summary>
        /// <param name="name">The name the blocks are built from, e.g. <c>Line1</c>.</param>
        /// <param name="active">The sending end, from <see cref="TcpLinkEnd.Active(string, int, int)"/>.</param>
        /// <param name="passive">The receiving end, from <see cref="TcpLinkEnd.Passive(string, int, int)"/>.</param>
        /// <param name="values">How many DInt values each message carries, 1 to <see cref="MaximumValues"/>.</param>
        /// <returns>The link.</returns>
        /// <exception cref="PortalException">
        /// <see cref="PortalErrorCode.InvalidParams"/> when the name breaks its rule, an end is missing, both ends hold one
        /// address, or the number of values is out of range.
        /// </exception>
        public static TcpLinkSpecification Create(string? name, TcpLinkEnd? active, TcpLinkEnd? passive, int values)
        {
            var linkName = CommunicationName.Parse(name, "name");

            if (active == null || passive == null)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, "A TCP link needs both ends: the active one that sends and the passive one that receives");
            }

            if (active.Address.Value == passive.Address.Value)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"Both ends are {active.Address}: a link joins two PLCs, and each must have its own address");
            }

            if (values < 1 || values > MaximumValues)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"values must be from 1 to {MaximumValues} DInt per message; got {values}");
            }

            return new TcpLinkSpecification(linkName, active, passive, values);
        }
    }
}
