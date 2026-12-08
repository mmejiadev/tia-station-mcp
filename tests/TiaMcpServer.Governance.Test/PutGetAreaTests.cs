using System;
using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>The partner's data a PUT or GET job moves: at most 40 DInt, the 160 bytes guaranteed with an S7-1200 partner.</remarks>
    [TestClass]
    public sealed class PutGetAreaTests
    {
        [TestMethod]
        [DataRow(0, 4)]
        [DataRow(PutGetArea.MaximumDbNumber + 1, 4)]
        [DataRow(31, 0)]
        [DataRow(31, PutGetArea.MaximumValues + 1, DisplayName = "more than the 160 bytes guaranteed with an S7-1200 partner")]
        public void Create_OutOfRange_IsRefused(int dbNumber, int values)
        {
            var exception = Assert.ThrowsException<PortalException>(() => PutGetArea.Create(PutGetOperation.Put, dbNumber, values));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        [DataRow(1, 1)]
        [DataRow(PutGetArea.MaximumDbNumber, PutGetArea.MaximumValues)]
        public void Create_AtTheLimits_IsAccepted(int dbNumber, int values)
        {
            var area = PutGetArea.Create(PutGetOperation.Get, dbNumber, values);

            Assert.AreEqual(dbNumber, area.DbNumber);
        }

        [TestMethod]
        [DataRow("put", PutGetOperation.Put)]
        [DataRow("get", PutGetOperation.Get)]
        public void ParseOperation_TheTwoWords_AreRead(string text, PutGetOperation expected)
        {
            Assert.AreEqual(expected, PutGetArea.ParseOperation(text));
        }

        [TestMethod]
        [DataRow("PUT")]
        [DataRow("delete")]
        [DataRow(null)]
        public void ParseOperation_AnythingElse_IsRefused(string? text)
        {
            Assert.ThrowsException<PortalException>(() => PutGetArea.ParseOperation(text));
        }

        [TestMethod]
        public void Create_ARefusal_NamesTheFieldAsTheToolsJsonDoes()
        {
            var exception = Assert.ThrowsException<PortalException>(() => PutGetArea.Create(PutGetOperation.Put, 31, 41));

            StringAssert.StartsWith(exception.Message, "area.values must", StringComparison.Ordinal);
        }
    }
}
