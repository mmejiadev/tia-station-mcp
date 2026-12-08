using System;
using System.Text;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>Writes the SCL of a PUT or GET job over a configured S7 connection, and of the partner's data block.</summary>
    /// <remarks>
    /// <para>
    /// The block follows the one measured on 2026-12-04 between two PLCSIM Advanced controllers. PUT and GET act on a
    /// rising edge of REQ and have no BUSY output, so the block keeps its own: a job is pending from the edge that starts it
    /// until DONE (NDR for GET) or ERROR ends it, and REQ rises again only after a cycle at FALSE - also when a job fails in
    /// the cycle it starts, where holding REQ high would never give another edge.
    /// </para>
    /// <para>
    /// The partner's DB is written as <c>DATA_BLOCK DB n</c> with standard access: in SCL source that fixes the number
    /// (measured 2026-12-06: the block is created as DB n, AutoNumber off), so the pointer the job uses and the block the
    /// partner holds cannot drift apart. WriteScl replaces a block of the same number on the partner, after backing it up.
    /// </para>
    /// </remarks>
    public static class PutGetGenerator
    {
        private const string ValueType = "DInt";
        private const int BytesPerValue = 4;
        private const string PutSuffix = "_Put";
        private const string GetSuffix = "_Get";
        private const string PutInstruction = "PUT";
        private const string GetInstruction = "GET";
        private const string PutCompleted = "DONE";
        private const string GetCompleted = "NDR";

        /// <summary>Writes the job's block and the partner's DB.</summary>
        /// <param name="job">The job, already checked by <see cref="PutGetSpecification.Create"/>.</param>
        /// <returns>Both sources.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="job"/> is null.</exception>
        public static PutGetProgram Generate(PutGetSpecification job)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job));
            }

            return new PutGetProgram(GenerateLocal(job), PartnerDbName(job.Area), WritePartnerDb(job.Area));
        }

        private static GeneratedBlock GenerateLocal(PutGetSpecification job)
        {
            var isPut = IsPut(job.Area.Operation);
            var blockName = job.Name.Value + (isPut ? PutSuffix : GetSuffix);
            var buffer = SclBlocks.WriteArrayType(job.Area.Values, ValueType);
            var source = new StringBuilder()
                .Append(SclBlocks.WriteHeader(blockName))
                .Append(isPut
                    ? $"   VAR_INPUT\n      enable : Bool;\n      values : {buffer};\n   END_VAR\n\n   VAR_OUTPUT\n"
                    : $"   VAR_INPUT\n      enable : Bool;\n   END_VAR\n\n   VAR_OUTPUT\n      values : {buffer};\n")
                .Append("      doneCount : DInt;\n      lastErrorStatus : Word;\n      errorCount : DInt;\n   END_VAR\n\n")
                .Append("   VAR\n      job : ").Append(isPut ? PutInstruction : GetInstruction).Append(";\n      buffer : ").Append(buffer).Append(";\n      req : Bool;\n      pending : Bool;\n   END_VAR\n\n")
                .Append("BEGIN\n")
                .Append(Describe(job)).Append('\n')
                .Append(isPut ? "\t// PUT reads the buffer until its job ends: it changes only between jobs, so one never mixes two cycles.\n\tIF NOT #pending THEN\n\t   #buffer := #values;\n\tEND_IF;\n\n" : string.Empty)
                .Append("\t// No BUSY output: pending runs from the edge that starts a job to the end of it, and REQ rises again after a cycle at FALSE.\n")
                .Append("\t#req := #enable AND NOT #pending AND NOT #req;\n")
                .Append("\t#job(REQ := #req, ID := ").Append(job.ConnectionId.SclLiteral).Append(", ADDR_1 := ").Append(WritePointer(job.Area))
                .Append(isPut ? ", SD_1 := #buffer);\n\n" : ", RD_1 := #buffer);\n\n")
                .Append(WriteCompletion(isPut ? PutCompleted : GetCompleted, isPut))
                .Append(SclBlocks.WriteErrorCounting("#job"))
                .Append("END_FUNCTION_BLOCK\n\n")
                .Append(SclBlocks.WriteInstanceDb(blockName));

            return new GeneratedBlock(blockName, blockName + SclBlocks.InstanceSuffix, source.ToString());
        }

        private static string WriteCompletion(string completed, bool isPut)
        {
            var copy = isPut ? string.Empty : "\t   #values := #buffer;\n";

            return $"\tIF #job.{completed} THEN\n{copy}\t   #doneCount := #doneCount + 1;\n\tEND_IF;\n\n"
                + $"\tIF #job.{completed} OR #job.ERROR THEN\n\t   #pending := FALSE;\n\tELSIF #req THEN\n\t   #pending := TRUE;\n\tEND_IF;\n\n";
        }

        private static string WritePartnerDb(PutGetArea area)
        {
            return $"DATA_BLOCK DB {SclBlocks.FormatNumber(area.DbNumber)}\n{{ S7_Optimized_Access := 'FALSE' }}\nVERSION : 0.1\nNON_RETAIN\n"
                + $"   VAR\n      values : {SclBlocks.WriteArrayType(area.Values, ValueType)};\n   END_VAR\n\n"
                + "BEGIN\n\nEND_DATA_BLOCK\n";
        }

        private static string Describe(PutGetSpecification job)
        {
            var area = job.Area;
            var action = IsPut(area.Operation) ? "writes into" : "reads";

            return $"\t// Generated by tia-station-mcp: {job.Name.Value}. {(IsPut(area.Operation) ? PutInstruction : GetInstruction)} {action} the partner's "
                + $"{PartnerDbName(area)}, bytes 0 to {SclBlocks.FormatNumber((area.Values * BytesPerValue) - 1)} ({SclBlocks.FormatNumber(area.Values)} DInt).\n"
                + $"\t// Over the S7 connection configured in TIA Portal with local ID {job.ConnectionId.SclLiteral}. The partner's DB must have standard access,\n"
                + "\t// and the partner must permit PUT/GET access from remote partners (CPU properties, Protection).\n";
        }

        private static string WritePointer(PutGetArea area)
        {
            return $"P#DB{SclBlocks.FormatNumber(area.DbNumber)}.DBX0.0 {ValueType.ToUpperInvariant()} {SclBlocks.FormatNumber(area.Values)}";
        }

        private static string PartnerDbName(PutGetArea area)
        {
            return "DB" + SclBlocks.FormatNumber(area.DbNumber);
        }

        private static bool IsPut(PutGetOperation operation)
        {
            return operation switch
            {
                PutGetOperation.Put => true,
                PutGetOperation.Get => false,
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised PUT/GET operation: {operation}")
            };
        }
    }
}
