namespace TiaMcpServer.Communications
{
    /// <summary>A generated function block and its instance DB, as SCL for one PLC.</summary>
    public sealed class GeneratedBlock
    {
        /// <summary>Creates the block.</summary>
        /// <param name="blockName">The function block's name, e.g. <c>Line1_Send</c>.</param>
        /// <param name="instanceName">Its instance DB's name, e.g. <c>Line1_Send_DB</c>.</param>
        /// <param name="scl">The SCL source holding both, ready for WriteScl.</param>
        public GeneratedBlock(string blockName, string instanceName, string scl)
        {
            BlockName = blockName;
            InstanceName = instanceName;
            Scl = scl;
        }

        /// <summary>The function block's name.</summary>
        public string BlockName { get; }

        /// <summary>The instance DB's name: the program calls it, e.g. <c>"Line1_Send_DB"(enable := TRUE, ...)</c>.</summary>
        public string InstanceName { get; }

        /// <summary>The SCL source holding the block and its instance DB.</summary>
        public string Scl { get; }
    }
}
