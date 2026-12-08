using System;
using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>The holding-register ranges MB_CLIENT takes, from the V21 help: 1 to 125 to read, 1 to 123 to write, 40001 to 49999.</remarks>
    [TestClass]
    public sealed class ModbusRegistersTests
    {
        [TestMethod]
        public void Create_TheMeasuredWrite_GivesModeOneAndAddress40011()
        {
            var registers = ModbusRegisters.Create(ModbusDirection.Write, 10, 4);

            Assert.AreEqual(1, registers.Mode);
            Assert.AreEqual(40011, registers.DataAddress);
            Assert.AreEqual(14, registers.ServerRegisterCount);
        }

        [TestMethod]
        public void Create_TheMeasuredRead_GivesModeZero()
        {
            var registers = ModbusRegisters.Create(ModbusDirection.Read, 10, 4);

            Assert.AreEqual(0, registers.Mode);
        }

        [TestMethod]
        [DataRow(ModbusDirection.Read, ModbusRegisters.MaximumRead)]
        [DataRow(ModbusDirection.Write, ModbusRegisters.MaximumWrite)]
        [DataRow(ModbusDirection.Write, 1, DisplayName = "one register, function 6, measured")]
        public void Create_CountAtItsLimits_IsAccepted(ModbusDirection direction, int count)
        {
            var registers = ModbusRegisters.Create(direction, 0, count);

            Assert.AreEqual(count, registers.Count);
        }

        [TestMethod]
        [DataRow(ModbusDirection.Read, ModbusRegisters.MaximumRead + 1)]
        [DataRow(ModbusDirection.Write, ModbusRegisters.MaximumWrite + 1, DisplayName = "124: within a read, too many to write")]
        [DataRow(ModbusDirection.Read, 0)]
        [DataRow(ModbusDirection.Write, -1)]
        public void Create_CountOutOfRange_IsRefused(ModbusDirection direction, int count)
        {
            var exception = Assert.ThrowsException<PortalException>(() => ModbusRegisters.Create(direction, 0, count));

            Assert.AreEqual(PortalErrorCode.InvalidParams, exception.Code);
        }

        [TestMethod]
        public void Create_TheLastRegisterReachable_IsAccepted()
        {
            var registers = ModbusRegisters.Create(ModbusDirection.Read, ModbusRegisters.LastRegister, 1);

            Assert.AreEqual(49999, registers.DataAddress);
        }

        [TestMethod]
        [DataRow(-1, 1)]
        [DataRow(ModbusRegisters.LastRegister + 1, 1, DisplayName = "50000 does not exist in this range")]
        [DataRow(ModbusRegisters.LastRegister, 2, DisplayName = "starts in range, ends past 49999")]
        public void Create_ARangeThatLeaves40001To49999_IsRefused(int first, int count)
        {
            Assert.ThrowsException<PortalException>(() => ModbusRegisters.Create(ModbusDirection.Write, first, count));
        }

        [TestMethod]
        [DataRow("read", ModbusDirection.Read)]
        [DataRow("write", ModbusDirection.Write)]
        public void ParseDirection_TheTwoWords_AreRead(string text, ModbusDirection expected)
        {
            Assert.AreEqual(expected, ModbusRegisters.ParseDirection(text));
        }

        [TestMethod]
        [DataRow("Write")]
        [DataRow("readwrite")]
        [DataRow("")]
        [DataRow(null)]
        public void ParseDirection_AnythingElse_IsRefused(string? text)
        {
            Assert.ThrowsException<PortalException>(() => ModbusRegisters.ParseDirection(text));
        }

        [TestMethod]
        public void Create_AnUnknownDirection_FailsLoudly()
        {
            var exception = Assert.ThrowsException<PortalException>(() => ModbusRegisters.Create((ModbusDirection)7, 0, 1));

            Assert.AreEqual(PortalErrorCode.InvalidState, exception.Code);
        }

        [TestMethod]
        public void Create_ARefusal_NamesTheFieldAsTheToolsJsonDoes()
        {
            var exception = Assert.ThrowsException<PortalException>(() => ModbusRegisters.Create(ModbusDirection.Read, 0, 126));

            StringAssert.StartsWith(exception.Message, "registers.count must", StringComparison.Ordinal);
        }
    }
}
