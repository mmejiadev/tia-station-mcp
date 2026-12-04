namespace TiaMcpServer.Governance.Tests
{
    /// <summary>Variants of the synthetic GSDML for the shapes TIA Portal V21's own files have and the first sample lacks.</summary>
    internal static class GsdReviewSamples
    {
        /// <summary>
        /// Two modules built like SINAMICS ones (<c>IDM_DRVPOSB</c> of the S200 GSDML): one from a fixed shared submodule, one
        /// whose subslot takes one of two telegrams; plus a parameter marked fixed with <c>Changeable="0"</c>.
        /// </summary>
        public static string WithSharedSubmodules()
        {
            var modules = @"
        <ModuleItem ID=""M_Fixed"">
          <ModuleInfo><Name TextId=""T_State""/></ModuleInfo>
          <UseableSubmodules><SubmoduleItemRef SubmoduleItemTarget=""S_Map"" AllowedInSubslots=""1"" FixedInSubslots=""1""/></UseableSubmodules>
        </ModuleItem>
        <ModuleItem ID=""M_Choice"">
          <ModuleInfo><Name TextId=""T_State""/></ModuleInfo>
          <UseableSubmodules>
            <SubmoduleItemRef SubmoduleItemTarget=""S_Map"" AllowedInSubslots=""1"" FixedInSubslots=""1""/>
            <SubmoduleItemRef SubmoduleItemTarget=""S_Tel1"" AllowedInSubslots=""2""/>
            <SubmoduleItemRef SubmoduleItemTarget=""S_Tel2"" AllowedInSubslots=""2""/>
          </UseableSubmodules>
        </ModuleItem>
      </ModuleList>
      <SubmoduleList>
        <SubmoduleItem ID=""S_Map"">
          <IOData><Input><DataItem DataType=""Unsigned32"" TextId=""T_In""/></Input><Output><DataItem DataType=""Unsigned16"" TextId=""T_Out""/></Output></IOData>
          <RecordDataList>
            <ParameterRecordDataItem Index=""200"" Length=""1"">
              <Name TextId=""T_Record""/>
              <Ref DataType=""Unsigned8"" ByteOffset=""0"" DefaultValue=""0"" Changeable=""0"" TextId=""T_Fixed""/>
            </ParameterRecordDataItem>
          </RecordDataList>
        </SubmoduleItem>
        <SubmoduleItem ID=""S_Tel1""><IOData><Input><DataItem DataType=""Unsigned16"" TextId=""T_In""/></Input></IOData></SubmoduleItem>
        <SubmoduleItem ID=""S_Tel2""><IOData><Input><DataItem DataType=""Unsigned32"" TextId=""T_In""/></Input></IOData></SubmoduleItem>
      </SubmoduleList>";

            return GsdSamples.Gsdml.Replace(@"
      </ModuleList>", modules);
        }
    }
}
