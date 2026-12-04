namespace TiaMcpServer.Governance.Tests
{
    /// <summary>Small device description files written for these tests, shaped like the ones TIA Portal V21 installs.</summary>
    internal static class GsdSamples
    {
        public const string GsdmlFileName = "GSDML-V2.31-Acme-Gripper-20240115.xml";

        public const string Gsdml = @"<?xml version=""1.0"" encoding=""iso-8859-1""?>
<ISO15745Profile xmlns=""http://www.profibus.com/GSDML/2003/11/DeviceProfile"">
  <ProfileHeader><ProfileIdentification>PROFINET Device Profile</ProfileIdentification></ProfileHeader>
  <ProfileBody>
    <DeviceIdentity VendorID=""0x0ABC"" DeviceID=""0x0042"">
      <InfoText TextId=""T_Device""/>
      <VendorName Value=""Acme Automation""/>
    </DeviceIdentity>
    <DeviceFunction><Family MainFamily=""I/O"" ProductFamily=""Gripper""/></DeviceFunction>
    <ApplicationProcess>
      <DeviceAccessPointList>
        <DeviceAccessPointItem ID=""DAP 1"" PhysicalSlots=""0..4"">
          <ModuleInfo><Name TextId=""T_Head""/><OrderNumber Value=""ACM-100""/></ModuleInfo>
          <VirtualSubmoduleList>
            <VirtualSubmoduleItem ID=""DAP 1"">
              <IOData/>
              <RecordDataList>
                <ParameterRecordDataItem Index=""130"" Length=""4"">
                  <Name TextId=""T_Record""/>
                  <Ref ValueItemTarget=""V_Mode"" DataType=""BitArea"" BitLength=""2"" ByteOffset=""2"" BitOffset=""0"" DefaultValue=""3"" AllowedValues=""0 1 2 3"" TextId=""T_Mode""/>
                  <Ref ValueItemTarget=""V_Enable"" DataType=""Bit"" ByteOffset=""2"" BitOffset=""7"" DefaultValue=""1"" AllowedValues=""0 1"" TextId=""T_Enable""/>
                  <Ref DataType=""Unsigned16"" ByteOffset=""0"" DefaultValue=""100"" AllowedValues=""10..1000"" TextId=""T_Time""/>
                  <Ref DataType=""Unsigned8"" ByteOffset=""3"" DefaultValue=""0"" Changeable=""false"" TextId=""T_Fixed""/>
                </ParameterRecordDataItem>
              </RecordDataList>
            </VirtualSubmoduleItem>
          </VirtualSubmoduleList>
        </DeviceAccessPointItem>
      </DeviceAccessPointList>
      <ModuleList>
        <ModuleItem ID=""M_State"">
          <ModuleInfo><Name TextId=""T_State""/><OrderNumber Value=""ACM-STATE""/></ModuleInfo>
          <VirtualSubmoduleList>
            <VirtualSubmoduleItem ID=""1"">
              <IOData>
                <Input><DataItem DataType=""OctetString"" Length=""8"" TextId=""T_In""/><DataItem DataType=""Unsigned16"" TextId=""T_In2""/></Input>
                <Output><DataItem DataType=""Float32"" TextId=""T_Out""/></Output>
              </IOData>
            </VirtualSubmoduleItem>
          </VirtualSubmoduleList>
        </ModuleItem>
        <ModuleItem ID=""M_Odd"">
          <ModuleInfo><Name TextId=""T_Odd""/></ModuleInfo>
          <VirtualSubmoduleList>
            <VirtualSubmoduleItem ID=""2""><IOData><Input><DataItem DataType=""SomethingNew"" TextId=""T_In""/></Input></IOData></VirtualSubmoduleItem>
          </VirtualSubmoduleList>
        </ModuleItem>
      </ModuleList>
      <ValueList>
        <ValueItem ID=""V_Mode""><Assignments><Assign Content=""0"" TextId=""T_Off""/><Assign Content=""3"" TextId=""T_Auto""/></Assignments></ValueItem>
        <ValueItem ID=""V_Enable""><Assignments><Assign Content=""0"" TextId=""T_No""/><Assign Content=""1"" TextId=""T_Yes""/></Assignments></ValueItem>
      </ValueList>
      <ExternalTextList>
        <PrimaryLanguage>
          <Text TextId=""T_Device"" Value=""Electric gripper, Größe 2""/>
          <Text TextId=""T_Head"" Value=""Gripper head""/>
          <Text TextId=""T_Record"" Value=""Settings""/>
          <Text TextId=""T_Mode"" Value=""Mode""/>
          <Text TextId=""T_Enable"" Value=""Enable""/>
          <Text TextId=""T_Time"" Value=""Close time""/>
          <Text TextId=""T_Fixed"" Value=""Reserved""/>
          <Text TextId=""T_State"" Value=""State 10 bytes""/>
          <Text TextId=""T_Off"" Value=""Off""/>
          <Text TextId=""T_Auto"" Value=""Automatic""/>
          <Text TextId=""T_No"" Value=""No""/>
          <Text TextId=""T_Yes"" Value=""Yes""/>
        </PrimaryLanguage>
      </ExternalTextList>
    </ApplicationProcess>
  </ProfileBody>
</ISO15745Profile>";

        public const string ProfibusFileName = "ACME0815.GSD";

        public const string Profibus = @";=== a test slave
#Profibus_DP
PrmText = 1
Text(0) = ""Off""
Text(1) = ""On; really""
EndPrmText
ExtUserPrmData = 7 ""Diagnosis""
Bit(2) 1 0-1
Prm_Text_Ref = 1
EndExtUserPrmData
ExtUserPrmData = 8 ""Filter time""
Unsigned8 3 1-10
EndExtUserPrmData
GSD_Revision = 5
Vendor_Name = ""ACME GmbH""   ; the vendor
Model_Name = ""Valve island \
 VI-16""
Ident_Number = 0x0815
OrderNumber = ""ACM-VI16""
Info_Text = ""Sixteen valves""
User_Prm_Data_Len = 4
Ext_User_Prm_Data_Ref(0) = 7
Ext_User_Prm_Data_Ref(1) = 8
Module = ""16 valves"" 0x21
1
EndModule
Module = ""1 word in"" 0x41,0x40,0x00
2
Ext_Module_Prm_Data_Len = 1
Ext_User_Prm_Data_Ref(0) = 8
EndModule
Module = ""32 bytes in/out"" 0xC1,0x1F,0x1F,0x00
3
EndModule
";
    }
}
