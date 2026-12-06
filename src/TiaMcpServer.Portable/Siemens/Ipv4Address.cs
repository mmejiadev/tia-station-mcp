using System.Globalization;
using System.Linq;

namespace TiaMcpServer.Siemens
{
    /// <summary>An IPv4 address written as TIA Portal writes it: four decimal numbers.</summary>
    /// <remarks>
    /// The forms <c>IPAddress.Parse</c> also takes (<c>10.1</c>, hexadecimal, white space inside) are refused, as TIA Portal
    /// shows none of them and a caller who wrote one meant something this type cannot be sure of. So is a leading zero
    /// (<c>192.168.010.1</c>): many tools read it as octal, 8, and taking it as 10 would point at another host in silence.
    /// </remarks>
    public sealed class Ipv4Address
    {
        private const int OctetCount = 4;
        private const int MaximumOctet = 255;
        private const int MaximumOctetDigits = 3;
        private const int BitsPerOctet = 8;
        private const uint OctetMask = 0xFF;
        private const uint ThisNetwork = 0x00000000;
        private const uint LoopbackNetwork = 0x7F000000;
        private const uint FirstOctetMask = 0xFF000000;
        private const uint FirstMulticast = 0xE0000000;

        private Ipv4Address(uint value)
        {
            Value = value;
        }

        /// <summary>The address as a 32-bit number, first octet highest.</summary>
        public uint Value { get; }

        /// <summary>
        /// Whether a single device can hold this address and be reached at it: not "this network" (0.x.x.x), not loopback
        /// (127.x.x.x), not multicast, reserved or broadcast (224.0.0.0 and above).
        /// </summary>
        /// <remarks>
        /// An address ending in .0 or .255 is not refused here: whether it is a subnet's network or broadcast address
        /// depends on a mask this type does not know, and with a mask of 255.255.0.0 both are ordinary hosts.
        /// </remarks>
        public bool IsUnicastHost =>
            (Value & FirstOctetMask) != ThisNetwork
            && (Value & FirstOctetMask) != LoopbackNetwork
            && Value < FirstMulticast;

        /// <summary>Reads an address.</summary>
        /// <param name="text">The address, e.g. <c>192.168.0.1</c>; white space around it is ignored.</param>
        /// <param name="what">What the address is, for the message, e.g. <c>partnerAddress</c>.</param>
        /// <returns>The address.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when it is not four decimal numbers from 0 to 255.</exception>
        public static Ipv4Address Parse(string? text, string what)
        {
            var parts = (text ?? string.Empty).Trim().Split('.');

            if (parts.Length != OctetCount || parts.Any(part => !IsOctet(part)))
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"{what} must be an IPv4 address written as four numbers, e.g. 192.168.0.1, with no leading zeros; got '{ProjectText.MakeOneLine(text)}'");
            }

            return new Ipv4Address(parts.Aggregate(0u, (sum, part) => (sum << BitsPerOctet) | uint.Parse(part, CultureInfo.InvariantCulture)));
        }

        /// <summary>One octet, numbered from 1 as <c>TCON_IP_v4.RemoteAddress.ADDR</c> numbers them.</summary>
        /// <param name="position">1 for the first octet, 4 for the last.</param>
        /// <returns>The octet.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when the position is not 1 to 4.</exception>
        public byte GetOctet(int position)
        {
            if (position < 1 || position > OctetCount)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"An IPv4 address has octets 1 to 4, not {position}");
            }

            return (byte)((Value >> (BitsPerOctet * (OctetCount - position))) & OctetMask);
        }

        /// <summary>Writes a 32-bit address in dotted form.</summary>
        /// <param name="address">The address.</param>
        /// <returns>E.g. <c>255.255.255.0</c>.</returns>
        public static string Format(uint address)
        {
            return string.Join(".", Enumerable.Range(0, OctetCount).Select(index => (address >> (BitsPerOctet * (OctetCount - 1 - index))) & OctetMask));
        }

        /// <summary>Writes the address in dotted form.</summary>
        /// <returns>E.g. <c>192.168.0.1</c>.</returns>
        public override string ToString()
        {
            return Format(Value);
        }

        private static bool IsOctet(string part)
        {
            return part.Length > 0
                && part.Length <= MaximumOctetDigits
                && (part.Length == 1 || part[0] != '0')
                && part.All(character => character >= '0' && character <= '9')
                && int.Parse(part, CultureInfo.InvariantCulture) <= MaximumOctet;
        }
    }
}
