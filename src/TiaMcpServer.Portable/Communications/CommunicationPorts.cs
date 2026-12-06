using System.Collections.Generic;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>The port numbers a connection set up by the program (TCON_IP_v4) may use.</summary>
    /// <remarks>
    /// <para>
    /// From the V21 help, "Assignment of port numbers": a programmed connection takes 1 to 49151 on an S7-1200 and on an
    /// S7-1500 below firmware V3.0, and 1 to 65535 from V3.0. The narrower range is the one held here, so what is generated
    /// runs on every CPU of both families; 0 is allowed only where the help allows it, as the local port of the end that
    /// establishes the connection, and the CPU then picks a free port above 49151 itself.
    /// </para>
    /// <para>
    /// Inside that range the CPU keeps some ports for its own services, and the help does not list them. Measured
    /// 2026-12-06 in PLCSIM Advanced V8 (CPU 1512C): a TRCV_C listening on 80, 102, 161, 443, 34962 or 34964 fails on every
    /// call with 16#80A2, "Local port is being used by the system", after compiling and downloading without a word. 34963,
    /// between the two PROFINET ports measured, is refused with them unmeasured: refusing a usable port costs a renumbering,
    /// accepting a used one costs a link that never comes up. 20, 21, 25, 53, 123, 502 and 4840 listened. A real CPU, or one
    /// with other services switched on (OPC UA uses 4840), can keep more.
    /// </para>
    /// </remarks>
    public static class CommunicationPorts
    {
        /// <summary>The highest port a programmed connection may name on every S7-1200 and S7-1500.</summary>
        public const int MaximumProgrammedPort = 49151;

        /// <summary>The local port of an active end that lets the CPU choose one.</summary>
        public const int AnyPort = 0;

        private static readonly HashSet<int> SystemPorts = new HashSet<int> { 80, 102, 161, 443, 34962, 34963, 34964 };

        /// <summary>Checks a port an end listens on, or the port a partner listens on: 1 to 49151, and not one the CPU keeps.</summary>
        /// <param name="port">The port.</param>
        /// <param name="what">What the port is, for the message, e.g. <c>passivePort</c>.</param>
        /// <returns>The port.</returns>
        /// <exception cref="PortalException">
        /// <see cref="PortalErrorCode.InvalidParams"/> outside 1 to 49151, or on a port the CPU uses for its own services.
        /// </exception>
        public static int RequireListening(int port, string what)
        {
            if (port < 1 || port > MaximumProgrammedPort)
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} must be a port from 1 to {MaximumProgrammedPort}, the range a programmed connection takes on every S7-1200 and S7-1500; got {port}");
            }

            if (SystemPorts.Contains(port))
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} {port} is used by the CPU itself (web server, S7 communication, SNMP or PROFINET): the instruction "
                        + "would fail with 16#80A2 on every call. Choose another, e.g. from 2000.");
            }

            return port;
        }

        /// <summary>Checks the local port of the end that establishes the connection: 0 (the CPU chooses), or a port <see cref="RequireListening"/> accepts.</summary>
        /// <param name="port">The port.</param>
        /// <param name="what">What the port is, for the message, e.g. <c>activeLocalPort</c>.</param>
        /// <returns>The port.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when it is neither 0 nor a port <see cref="RequireListening"/> accepts.</exception>
        public static int RequireActiveLocal(int port, string what)
        {
            return port == AnyPort ? AnyPort : RequireListening(port, what);
        }
    }
}
