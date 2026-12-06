namespace TiaMcpServer.Siemens
{
    /// <summary>Says why a project or session did not open when TIA Portal gave no reason of its own.</summary>
    /// <remarks>
    /// Opening answers false on more than one road: no TIA Portal connected, and, with one connected, a project that did not
    /// come back - the user's TIA Portal holding it under a path that does not compare equal, or closing it between the
    /// scan and the attach. Until 2026-12-04 every road said "Failed to open project", which sent the caller to look at the
    /// project when what had failed was the connection before it. The two are told apart by asking whether a TIA Portal is
    /// connected, never by assuming which road was taken.
    /// </remarks>
    public static class ProjectOpenFailures
    {
        /// <summary>The failure to report for a project that did not open.</summary>
        /// <param name="isPortalConnected">Whether this server is connected to a TIA Portal at all.</param>
        /// <param name="path">The project or session asked for.</param>
        /// <returns>
        /// <see cref="PortalErrorCode.InvalidState"/> naming <c>Connect</c> and TIA Portal's Openness prompt when no TIA
        /// Portal is connected; otherwise <see cref="PortalErrorCode.ExportFailed"/>, an operation failure, saying TIA
        /// Portal did not hand the project back, without the path, which the caller's own failure text already names.
        /// </returns>
        public static PortalException Explain(bool isPortalConnected, string? path)
        {
            if (!isPortalConnected)
            {
                return new PortalException(
                    PortalErrorCode.InvalidState,
                    $"'{path}' was not opened: no TIA Portal is connected. Call Connect first; if it fails with a security "
                        + "error, TIA Portal is waiting for someone to allow this server in its Openness prompt.");
            }

            return new PortalException(
                PortalErrorCode.ExportFailed,
                "TIA Portal is connected but did not hand the project back. If another TIA Portal "
                    + "holds it, Connect with its projectPath attaches to that one; otherwise open it again.");
        }
    }
}
