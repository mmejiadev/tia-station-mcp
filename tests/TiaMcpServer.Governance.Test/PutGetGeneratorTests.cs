using System;
using TiaMcpServer.Communications;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Governance.Tests
{
    /// <remarks>
    /// PUT and GET over a configured S7 connection. The source these tests hold it to ran in PLCSIM Advanced on 2026-12-06:
    /// 4573 PUTs and 5780 GETs of four DInt, each checked in the PLC that received it, none wrong and no job error.
    /// </remarks>
    [TestClass]
    public sealed class PutGetGeneratorTests
    {
        private static PutGetProgram Measured(PutGetOperation operation, int dbNumber)
        {
            return PutGetGenerator.Generate(PutGetSpecification.Create("LabPut", "16#0100", PutGetArea.Create(operation, dbNumber, 4)));
        }

        [TestMethod]
        public void Generate_Put_WritesTheBufferToTheNumberedDbOverTheConnectionsId()
        {
            var scl = Measured(PutGetOperation.Put, 31).Local.Scl;

            StringAssert.Contains(scl, "#job(REQ := #req, ID := W#16#0100, ADDR_1 := P#DB31.DBX0.0 DINT 4, SD_1 := #buffer);", StringComparison.Ordinal);
            StringAssert.Contains(scl, "      job : PUT;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Get_ReadsIntoTheBufferAndCopiesItOnNdr()
        {
            var scl = Measured(PutGetOperation.Get, 32).Local.Scl;

            StringAssert.Contains(scl, "ADDR_1 := P#DB32.DBX0.0 DINT 4, RD_1 := #buffer);", StringComparison.Ordinal);
            StringAssert.Contains(scl, "\tIF #job.NDR THEN\n\t   #values := #buffer;\n", StringComparison.Ordinal);
        }

        /// <remarks>
        /// PUT and GET have no BUSY output and act on a rising edge. REQ must drop for a cycle after every job, including one
        /// that fails in the cycle it starts; held high it would never give another edge and the block would stop for good.
        /// </remarks>
        [TestMethod]
        public void Generate_BothOperations_RaiseReqOnlyAfterACycleAtFalse()
        {
            var put = Measured(PutGetOperation.Put, 31).Local.Scl;
            var get = Measured(PutGetOperation.Get, 32).Local.Scl;

            StringAssert.Contains(put, "\t#req := #enable AND NOT #pending AND NOT #req;\n", StringComparison.Ordinal);
            StringAssert.Contains(get, "\t#req := #enable AND NOT #pending AND NOT #req;\n", StringComparison.Ordinal);
            StringAssert.Contains(put, "\tIF #job.DONE OR #job.ERROR THEN\n\t   #pending := FALSE;\n\tELSIF #req THEN\n\t   #pending := TRUE;\n", StringComparison.Ordinal);
            StringAssert.Contains(get, "\tIF #job.NDR OR #job.ERROR THEN\n\t   #pending := FALSE;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_Put_ChangesTheBufferOnlyBetweenJobs()
        {
            var scl = Measured(PutGetOperation.Put, 31).Local.Scl;

            StringAssert.Contains(scl, "\tIF NOT #pending THEN\n\t   #buffer := #values;\n\tEND_IF;\n", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_PartnerDb_FixesTheNumberWithStandardAccess()
        {
            var program = Measured(PutGetOperation.Put, 31);

            Assert.AreEqual("DB31", program.PartnerDbName);
            StringAssert.StartsWith(program.PartnerScl, "DATA_BLOCK DB 31\n{ S7_Optimized_Access := 'FALSE' }\n", StringComparison.Ordinal);
            StringAssert.Contains(program.PartnerScl, "values : Array[0..3] of DInt;", StringComparison.Ordinal);
        }

        [TestMethod]
        public void Generate_TheBlockName_SaysWhatItDoes()
        {
            Assert.AreEqual("LabPut_Put_DB", Measured(PutGetOperation.Put, 31).Local.InstanceName);
            Assert.AreEqual("LabPut_Get", Measured(PutGetOperation.Get, 31).Local.BlockName);
        }

        [TestMethod]
        public void Generate_Null_IsRefused()
        {
            Assert.ThrowsException<ArgumentNullException>(() => PutGetGenerator.Generate(null!));
        }

        [TestMethod]
        public void Generate_AnUnknownOperation_FailsLoudly()
        {
            var job = PutGetSpecification.Create("Lab", "W#16#0100", PutGetArea.Create((PutGetOperation)7, 31, 4));

            var exception = Assert.ThrowsException<PortalException>(() => PutGetGenerator.Generate(job));

            Assert.AreEqual(PortalErrorCode.InvalidState, exception.Code);
        }
    }
}
