using System;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// OpenProject said only "Failed to open project" until 2026-12-04, measured with a freshly built server whose
    /// connection waited in TIA Portal's Openness prompt. The cause is now told apart by asking whether a TIA Portal is
    /// connected, never assumed.
    /// </remarks>
    [TestClass]
    public sealed class ProjectOpenFailuresTests
    {
        [TestMethod]
        public void Explain_NoPortalConnected_IsInvalidStateNamingConnectAndThePrompt()
        {
            var failure = ProjectOpenFailures.Explain(isPortalConnected: false, @"C:\lab\CommTcp.ap21");

            Assert.AreEqual(PortalErrorCode.InvalidState, failure.Code);
            StringAssert.Contains(failure.Message, "no TIA Portal is connected", StringComparison.Ordinal);
            StringAssert.Contains(failure.Message, "Call Connect", StringComparison.Ordinal);
            StringAssert.Contains(failure.Message, "Openness prompt", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Explain_PortalConnected_IsAnOperationFailureThatDoesNotBlameTheConnection()
        {
            var failure = ProjectOpenFailures.Explain(isPortalConnected: true, @"C:\lab\CommTcp.ap21");

            Assert.AreEqual(PortalErrorCode.ExportFailed, failure.Code);
            Assert.AreEqual(-1, failure.Message.IndexOf("no TIA Portal is connected", StringComparison.Ordinal));
            StringAssert.Contains(failure.Message, "did not hand the project back", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Explain_PortalConnected_NamesATool_ThatExistsAndCanReachTheOtherPortal()
        {
            var failure = ProjectOpenFailures.Explain(isPortalConnected: true, @"C:\lab\CommTcp.ap21");

            StringAssert.Contains(failure.Message, "Connect with its projectPath", StringComparison.Ordinal);
            Assert.AreEqual(-1, failure.Message.IndexOf("GetProjects", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Explain_NoPortalConnected_NamesTheProjectAskedFor()
        {
            var failure = ProjectOpenFailures.Explain(isPortalConnected: false, @"C:\lab\CommTcp.ap21");

            StringAssert.Contains(failure.Message, @"'C:\lab\CommTcp.ap21'", StringComparison.Ordinal);
        }

        /// <remarks>An operation failure is reported after the caller's own "Failed to open project '...'": naming the path again repeated it.</remarks>
        [TestMethod]
        public void Explain_PortalConnected_LeavesThePathToTheCaller()
        {
            var failure = ProjectOpenFailures.Explain(isPortalConnected: true, @"C:\lab\CommTcp.ap21");

            Assert.AreEqual(-1, failure.Message.IndexOf("CommTcp.ap21", StringComparison.Ordinal));
        }
    }
}
