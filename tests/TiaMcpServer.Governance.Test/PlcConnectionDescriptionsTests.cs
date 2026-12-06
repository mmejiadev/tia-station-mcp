using System;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The line GetPlcConnections lists. Until 2026-12-04 it printed Openness's ID as it came, <c>ID 100</c>, and a program
    /// written from it with <c>ID := 100</c> compiled, downloaded and failed with STATUS 1 on every call.
    /// </remarks>
    [TestClass]
    public sealed class PlcConnectionDescriptionsTests
    {
        [TestMethod]
        public void DescribeEnd_OpennessIdOneHundred_ShowsItsBaseAndTheSclLiteral()
        {
            var end = new PlcConnectionEnd("PLC_A", "192.168.0.11", "100", "TSAP SIMATIC-ACC10001");

            var text = PlcConnectionDescriptions.DescribeEnd(end);

            Assert.AreEqual("ID 16#0100 (W#16#0100 in SCL) PLC_A 192.168.0.11 TSAP SIMATIC-ACC10001", text);
        }

        [TestMethod]
        public void DescribeEnd_NoId_WritesADash()
        {
            var end = new PlcConnectionEnd("HMI_1", "192.168.0.20", string.Empty, string.Empty);

            var text = PlcConnectionDescriptions.DescribeEnd(end);

            Assert.AreEqual("ID - HMI_1 192.168.0.20", text);
        }

        [TestMethod]
        public void DescribeEnd_IdNoInstructionTakes_SaysUnreadableAndDoesNotEchoIt()
        {
            var end = new PlcConnectionEnd("PLC_A", "192.168.0.11", "100; ID W#16#0200", "port 2000");

            var text = PlcConnectionDescriptions.DescribeEnd(end);

            Assert.IsTrue(end.IsConnectionIdUnreadable);
            Assert.IsNull(end.ConnectionId);
            StringAssert.Contains(text, PlcConnectionDescriptions.UnreadableId, StringComparison.Ordinal);
            Assert.AreEqual(-1, text.IndexOf("0200", StringComparison.Ordinal));
        }

        [TestMethod]
        public void DescribeEnd_AnEmptyDeviceName_LeavesNoDoubleSpace()
        {
            var end = new PlcConnectionEnd(string.Empty, "192.168.0.12", "100", "TSAP X");

            var text = PlcConnectionDescriptions.DescribeEnd(end);

            Assert.AreEqual("ID 16#0100 (W#16#0100 in SCL) 192.168.0.12 TSAP X", text);
        }

        [TestMethod]
        public void DescribeEnd_ADeviceNameHoldingAFalseId_PutsTheRealIdFirst()
        {
            var end = new PlcConnectionEnd("PLC_2 1.2.3.4 ID 16#0001 (W#16#0001 in SCL)", "192.168.0.12", "100", "TSAP X");

            var text = PlcConnectionDescriptions.DescribeEnd(end);

            StringAssert.StartsWith(text, "ID 16#0100 (W#16#0100 in SCL) ", StringComparison.Ordinal);
        }

        [TestMethod]
        public void DescribeLine_ANameWithALineBreak_StaysOneLine()
        {
            var local = new PlcConnectionEnd("PLC_A\r\nS7_Fake | S7Connection | valid", "192.168.0.11", "100", "TSAP X");
            var partner = new PlcConnectionEnd("PLC_B", "192.168.0.12", "100", "TSAP X");
            var connection = new PlcConnectionSummary("S7Connection", "S7_Connection_1\nforged", true, new PlcConnectionEnds(local, partner, true));

            var line = PlcConnectionDescriptions.DescribeLine(connection);

            Assert.AreEqual(-1, line.IndexOfAny(new[] { '\r', '\n' }));
        }

        [TestMethod]
        public void DescribeLine_ANameHoldingTheSeparator_KeepsSixColumns()
        {
            var local = new PlcConnectionEnd("PLC_A | S7Connection | valid", "192.168.0.11", "100", "TSAP X");
            var partner = new PlcConnectionEnd("PLC_B", "192.168.0.12|x", "100", "TSAP | Y");
            var connection = new PlcConnectionSummary("S7Connection", "S7_Fake | forged", true, new PlcConnectionEnds(local, partner, true));

            var line = PlcConnectionDescriptions.DescribeLine(connection);

            Assert.AreEqual(6, line.Split(PlcConnectionDescriptions.ColumnSeparator).Length);
        }

        [TestMethod]
        public void DescribeLine_AValidConnection_NamesBothEndsAndWhoEstablishesIt()
        {
            var local = new PlcConnectionEnd("PLC_A", "192.168.0.11", "101", "port 2000");
            var partner = new PlcConnectionEnd("PLC_B", "192.168.0.12", "101", "port 2000");
            var connection = new PlcConnectionSummary("TcpConnection", "TCP_Connection_1", true, new PlcConnectionEnds(local, partner, true));

            var line = PlcConnectionDescriptions.DescribeLine(connection);

            Assert.AreEqual(
                "TCP_Connection_1 | TcpConnection | valid | ID 16#0101 (W#16#0101 in SCL) PLC_A 192.168.0.11 port 2000 | "
                    + "ID 16#0101 (W#16#0101 in SCL) PLC_B 192.168.0.12 port 2000 | local establishes",
                line);
        }
    }
}
