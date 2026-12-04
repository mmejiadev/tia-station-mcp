using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>
    /// One parameter record of a device or module: the bytes TIA Portal sends it at start-up, and what each part means.
    /// </summary>
    /// <remarks>
    /// The index is the record number Openness' <c>GsdDeviceItem.GetPrmData</c> and <c>SetPrmData</c> take as
    /// <c>dsNumber</c>. A PROFIBUS GSD has one record, its user parameter data, given index 0 here.
    /// </remarks>
    public sealed class GsdParameterRecord
    {
        /// <summary>Creates a record.</summary>
        /// <param name="index">The record number.</param>
        /// <param name="length">Its length in bytes.</param>
        /// <param name="name">Its text in the file's primary language.</param>
        /// <param name="parameters">The parameters inside it, in the file's order.</param>
        public GsdParameterRecord(int index, int length, string name, IReadOnlyList<GsdParameter> parameters)
        {
            Index = index;
            Length = length;
            Name = name ?? string.Empty;
            Parameters = parameters ?? new List<GsdParameter>();
        }

        /// <summary>The record number.</summary>
        public int Index { get; }

        /// <summary>Its length in bytes.</summary>
        public int Length { get; }

        /// <summary>Its text in the file's primary language.</summary>
        public string Name { get; }

        /// <summary>The parameters inside it, in the file's order.</summary>
        public IReadOnlyList<GsdParameter> Parameters { get; }
    }
}
