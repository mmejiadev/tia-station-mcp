using System;
using TiaMcpServer.Communications;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// The SCL of both ends of a Modbus TCP link. The source these tests hold it to ran in PLCSIM Advanced on 2026-12-06,
    /// each request checked in the PLC in the cycle it completed: 2833 writes of four registers, 3817 reads of four and 2932
    /// writes of one, none wrong and no communication error.
    /// </remarks>
    [TestClass]
    public sealed class ModbusLinkGeneratorTests
    {
        private static ModbusLinkProgram Measured(ModbusDirection direction)
        {
            return ModbusLinkGenerator.Generate(ModbusLinkSpecification.Create(
                "LabMbW",
                TcpLinkEnd.Active("192.168.0.11", 0, 9, "client"),
                TcpLinkEnd.Passive("192.168.0.12", 505, 9, "server"),
                ModbusRegisters.Create(direction, 10, 4)));
        }

        [TestMethod]
        public void Generate_Client_NamesTheServersAddressAndPort()
        {
            var scl = Measured(ModbusDirection.Write).Client.Scl;

            StringAssert.Contains(scl, "\t#conn.ActiveEstablished := TRUE;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemoteAddress.ADDR[4] := 12;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemotePort := 505;\n\t#conn.LocalPort := 0;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Server_AnswersOnlyTheClientsAddress()
        {
            var scl = Measured(ModbusDirection.Write).Server.Scl;

            StringAssert.Contains(scl, "\t#conn.ActiveEstablished := FALSE;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.RemoteAddress.ADDR[1] := 192;\n\t#conn.RemoteAddress.ADDR[2] := 168;\n"
                + "\t#conn.RemoteAddress.ADDR[3] := 0;\n\t#conn.RemoteAddress.ADDR[4] := 11;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\t#conn.LocalPort := 505;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Write_CallsModeOneWithTheRegistersAndRefreshesTheBufferBetweenRequests()
        {
            var scl = Measured(ModbusDirection.Write).Client.Scl;

            StringAssert.Contains(scl, "MB_MODE := 1, MB_DATA_ADDR := 40011, MB_DATA_LEN := 4,", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\tIF NOT #client.BUSY THEN\n\t   #buffer := #values;\n\tEND_IF;\n", StringComparison.Ordinal);
            StringAssert.Contains(scl, "   VAR_INPUT\n      enable : Bool;\n      values : Array[0..3] of Word;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Read_CallsModeZeroAndCopiesTheReplyOnDone()
        {
            var scl = Measured(ModbusDirection.Read).Client.Scl;

            StringAssert.Contains(scl, "MB_MODE := 0, MB_DATA_ADDR := 40011, MB_DATA_LEN := 4,", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\tIF #client.DONE THEN\n\t   #values := #buffer;\n", StringComparison.Ordinal);
            Assert.AreEqual(-1, scl.IndexOf("#buffer := #values", StringComparison.Ordinal));
        }

        [TestMethod]
        public void Generate_Client_RequestsWhileEnabledAndDisconnectsWhenNot()
        {
            var scl = Measured(ModbusDirection.Read).Client.Scl;

            StringAssert.Contains(scl, "#client(REQ := #enable, DISCONNECT := NOT #enable,", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Server_HoldsEnoughRegistersInAGlobalDb()
        {
            var program = Measured(ModbusDirection.Write);

            StringAssert.StartsWith(program.Server.Scl, "DATA_BLOCK \"LabMbW_Registers\"\n", StringComparison.Ordinal);
            StringAssert.Contains(program.Server.Scl, "registers : Array[0..13] of Word;", StringComparison.Ordinal);
            StringAssert.Contains(program.Server.Scl, "MB_HOLD_REG := \"LabMbW_Registers\".registers,", StringComparison.Ordinal);
            Assert.AreEqual("\"LabMbW_Registers\".registers", program.RegistersName);
        }

        [TestMethod]
        public void Generate_BothEnds_DeclareTheirBlockAndInstanceDb()
        {
            var program = Measured(ModbusDirection.Write);

            Assert.AreEqual("LabMbW_Client_DB", program.Client.InstanceName);
            Assert.AreEqual("LabMbW_Server_DB", program.Server.InstanceName);
            StringAssert.Contains(program.Server.Scl, "DATA_BLOCK \"LabMbW_Server_DB\"\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Null_IsRefused()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ModbusLinkGenerator.Generate(null!));
        }
    }
}
