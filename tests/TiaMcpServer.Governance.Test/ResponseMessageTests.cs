using TiaMcpServer.ModelContextProtocol;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>What a background job keeps of an answer that has no lists of its own.</remarks>
    [TestClass]
    public sealed class ResponseMessageTests
    {
        [TestMethod]
        public void DescribeAsJobResult_APlainAnswer_IsItsMessage()
        {
            var response = new ResponseMessage { Message = "Project saved" };

            var text = response.DescribeAsJobResult();

            Assert.AreEqual("Project saved", text);
        }

        [TestMethod]
        public void DescribeAsJobResult_NoMessage_IsEmpty()
        {
            var response = new ResponseMessage();

            var text = response.DescribeAsJobResult();

            Assert.AreEqual(string.Empty, text);
        }
    }
}
