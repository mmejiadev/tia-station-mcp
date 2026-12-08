using System.ComponentModel;
using System.Text.Json.Serialization;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>The partner's data a PUT or GET job moves, as a caller writes it in <c>GeneratePutGet</c>: unchecked until it becomes a <c>PutGetArea</c>.</summary>
    public sealed class PutGetAreaArgument
    {
        /// <summary>Creates the argument; System.Text.Json calls this when it reads the caller's object.</summary>
        /// <param name="operation"><c>put</c> or <c>get</c>.</param>
        /// <param name="remoteDbNumber">The partner's DB number.</param>
        /// <param name="values">How many DInt the job moves.</param>
        [JsonConstructor]
        public PutGetAreaArgument(string? operation, int remoteDbNumber, int values)
        {
            Operation = operation;
            RemoteDbNumber = remoteDbNumber;
            Values = values;
        }

        /// <summary><c>put</c> or <c>get</c>.</summary>
        [Description("'put': write this PLC's values into the partner's DB; 'get': read the partner's DB")]
        public string? Operation { get; }

        /// <summary>The partner's DB number.</summary>
        [Description("The partner's DB number, 1 to 59999. The generated partner DB takes this number and replaces a block that has it")]
        public int RemoteDbNumber { get; }

        /// <summary>How many DInt the job moves.</summary>
        [Description("How many DInt the job moves from the DB's byte 0, 1 to 40 (160 bytes, guaranteed with any S7-1200 or S7-1500 partner)")]
        public int Values { get; }
    }
}
