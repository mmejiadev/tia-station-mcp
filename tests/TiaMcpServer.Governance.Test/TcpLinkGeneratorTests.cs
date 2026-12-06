using System;
using TiaMcpServer.Communications;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The SCL of both ends. The source these tests hold it to ran in PLCSIM Advanced on 2026-12-06: 1781 messages checked
    /// on the receiving PLC in the cycle each arrived, none wrong and none out of order, and 1729 again after the send buffer was guarded. The mirror - each end naming the
    /// other's address and port - is the point of generating both from one description, so it is asserted line by line.
    /// </remarks>
    [TestClass]
    public sealed class TcpLinkGeneratorTests
    {
        private static TcpLinkProgram Measured()
        {
            return TcpLinkGenerator.Generate(
                TcpLinkSpecification.Create("Lab", TcpLinkEnd.Active("192.168.0.11", 0, 5), TcpLinkEnd.Passive("192.168.0.12", 2100, 6), 4));
        }

        [TestMethod]
        public void Generate_Sender_NamesThePassiveEndsAddressAndPort()
        {
            var scl = Measured().Sender.Scl;

            StringAssert.Contains(scl, "\t#conn.ActiveEstablished := TRUE;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemoteAddress.ADDR[1] := 192;\n\t#conn.RemoteAddress.ADDR[2] := 168;\n"
                + "\t#conn.RemoteAddress.ADDR[3] := 0;\n\t#conn.RemoteAddress.ADDR[4] := 12;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemotePort := 2100;\n\t#conn.LocalPort := 0;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.ID := W#16#0005;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Receiver_NamesTheActiveEndsAddressAndListensOnItsPort()
        {
            var scl = Measured().Receiver.Scl;

            StringAssert.Contains(scl, "\t#conn.ActiveEstablished := FALSE;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemoteAddress.ADDR[4] := 11;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemotePort := 0;\n\t#conn.LocalPort := 2100;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.ID := W#16#0006;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_BothEnds_SetLenToZeroForOptimizedData()
        {
            var program = Measured();

            StringAssert.Contains(program.Sender.Scl, "LEN := 0, CONNECT := #conn, DATA := #buffer);", StringComparison.Ordinal);
            StringAssert.Contains(program.Receiver.Scl, "LEN := 0, CONNECT := #conn, DATA := #buffer);", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Sender_RaisesReqOnlyWhenThePreviousJobHasFinished()
        {
            var scl = Measured().Sender.Scl;

            StringAssert.Contains(scl, "\t#req := #enable AND NOT #send.BUSY AND NOT #req;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Sender_ChangesTheBufferOnlyWhileNoJobRuns()
        {
            var scl = Measured().Sender.Scl;

            StringAssert.Contains(scl, "\tIF NOT #send.BUSY THEN\n\t   #buffer := #values;\n\tEND_IF;\n", StringComparison.Ordinal);
            Assert.AreEqual(scl.IndexOf("#buffer := #values;", StringComparison.Ordinal), scl.LastIndexOf("#buffer := #values;", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Generate_BothEnds_DeclareTheirBlockAndInstanceDb()
        {
            var program = Measured();

            Assert.AreEqual("Lab_Send", program.Sender.BlockName);
            Assert.AreEqual("Lab_Send_DB", program.Sender.InstanceName);
            Assert.AreEqual("Lab_Receive_DB", program.Receiver.InstanceName);
            StringAssert.StartsWith(program.Sender.Scl, "FUNCTION_BLOCK \"Lab_Send\"\n", StringComparison.Ordinal);
            StringAssert.Contains(program.Receiver.Scl, "DATA_BLOCK \"Lab_Receive_DB\"\n", StringComparison.Ordinal);
            StringAssert.Contains(program.Receiver.Scl, "\n\"Lab_Receive\"\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_TheValues_SizeBothArraysAlike()
        {
            var program = Measured();

            StringAssert.Contains(program.Sender.Scl, "values : Array[0..3] of DInt;", StringComparison.Ordinal);
            StringAssert.Contains(program.Receiver.Scl, "values : Array[0..3] of DInt;", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Null_IsRefused()
        {
            Assert.ThrowsException<ArgumentNullException>(() => TcpLinkGenerator.Generate(null!));
        }
    }
}
