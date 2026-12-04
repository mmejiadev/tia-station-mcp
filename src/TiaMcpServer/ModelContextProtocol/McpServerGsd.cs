using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TiaMcpServer.Gsd;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>
    /// Device description files (GSDML for PROFINET, GSD for PROFIBUS), read from disk. None of these tools asks TIA Portal
    /// anything, so they work with TIA Portal closed and never wait on the Openness gate.
    /// </remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "FindGsdFiles"), Description("Find the right device description file (GSDML for a PROFINET device, GSD for a PROFIBUS slave) by what you know about the device: vendor, product, family or order number, e.g. 'universal robots', 'G120', '6GK1 415-2BA'. Searches the files shipped with this TIA Portal and those installed on this machine, and a folder of your own (e.g. where a vendor's download was unpacked). Every word must appear; newest version first. Each result says whether it is in TIA Portal's hardware catalogue (installState: Shipped, Installed, CopiedNotCompiled or NotInstalled), and its head modules with the typeIdentifier AddDevice takes. Then GetGsdFile describes its modules and parameters. Needs no connection and no project; TIA Portal may be closed.")]
        public static ResponseGsdFiles FindGsdFiles(
            [Description("query: words a file must all contain, e.g. 'universal robots' or '6GK1 415'; empty lists every file")] string query = "",
            [Description("folder: an extra folder to search, with its sub-folders, e.g. 'C:\\Users\\me\\Downloads\\robot-gsd'; empty for the catalogue's folders only")] string folder = "")
        {
            try
            {
                var catalogue = Siemens.GsdCatalogLocation.ForThisMachine();
                var folders = new List<GsdFolder> { new GsdFolder(catalogue.Shipped, true), new GsdFolder(catalogue.Installed, true) };
                if (!string.IsNullOrWhiteSpace(folder))
                {
                    folders.Add(new GsdFolder(RequireFolder(folder), false));
                }

                var scan = GsdScanner.Scan(folders);
                var found = GsdSearch.Find(scan.Found, query);

                return DescribeFoundGsdFiles(found, scan, catalogue, query);
            }
            catch (Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to search device description files for '{query}'");
            }
        }

        [McpServerTool(Name = "GetGsdFile"), Description("Describe one device description file (GSDML or PROFIBUS GSD), by its path from FindGsdFiles or GetProjectGsdFiles: vendor, device, whether it is in TIA Portal's catalogue, each head module and module with its typeIdentifier (for AddDevice and PlugModule), order number and input and output bytes. Give itemId (a head module's or module's id) to get that item's parameter records: each parameter's name, byte and bit position, data type, default, allowed values and the text of each value - the meaning of the bytes a GSD device's parameters are stored as. Reads the file only; TIA Portal may be closed.")]
        public static ResponseGsdFiles GetGsdFile(
            [Description("path: the device description file, e.g. 'C:\\ProgramData\\Siemens\\Automation\\Portal V21\\data\\xdd\\gsd\\gsdml-v2.31-ur-ur-20160505\\gsdml-v2.31-ur-ur-20160505.xml'")] string path,
            [Description("itemId: a head module's or module's id from the first answer, e.g. 'DAP 1' or 'ID_Mod_11'; empty for the whole file without parameters")] string itemId = "")
        {
            try
            {
                var found = new GsdFound(path, false, GsdFileLoader.Load(path));
                var state = GsdInstallations.Read(Siemens.GsdCatalogLocation.ForThisMachine()).StateOf(found.Description.Source.FileName);
                var content = string.IsNullOrWhiteSpace(itemId) ? GsdDescriptionWriter.Detail(found, state) : GsdDescriptionWriter.Item(found, itemId);

                return new ResponseGsdFiles(content)
                {
                    Message = string.IsNullOrWhiteSpace(itemId)
                        ? $"'{found.Description.Source.FileName}': {found.Description.AccessPoints.Count} head module(s), {found.Description.Modules.Count} module(s); {state}"
                        : $"'{itemId}' of '{found.Description.Source.FileName}'",
                    Meta = new JsonObject { ["timestamp"] = DateTime.Now, ["success"] = true, ["installState"] = state.ToString() }
                };
            }
            catch (Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to read the device description '{path}'");
            }
        }

        [McpServerTool(Name = "GetProjectGsdFiles"), Description("List the device description files (GSDML, GSD) a TIA Portal project carries in its AdditionalFiles\\GSD folder - TIA Portal saves there every one the project uses - and whether each is in this machine's hardware catalogue. A project copied from another machine may use devices this TIA Portal does not know: those show installState NotInstalled and must be installed (Options > Manage general station description files, pointing at the folder given here) before the project's GSD devices can be edited. Reads files only: give the project folder or its .ap21 file, open or not.")]
        public static ResponseGsdFiles GetProjectGsdFiles(
            [Description("projectPath: the project folder or its project file, e.g. 'C:\\Projects\\Cell\\Cell.ap21'")] string projectPath)
        {
            try
            {
                var folder = ProjectGsdFolder.Of(projectPath);
                var installations = GsdInstallations.Read(Siemens.GsdCatalogLocation.ForThisMachine());
                var scan = GsdScanner.Scan(new[] { new GsdFolder(folder, false) });
                var files = new JsonArray(scan.Found.Select(found => GsdDescriptionWriter.Summary(found, installations.StateOf(found.Description.Source.FileName))).ToArray<System.Text.Json.Nodes.JsonNode?>());
                var missing = files.Count(file => file!["installState"]!.GetValue<string>() != nameof(GsdInstallState.Installed) && file!["installState"]!.GetValue<string>() != nameof(GsdInstallState.Shipped));

                return new ResponseGsdFiles(new JsonObject { ["folder"] = folder, ["files"] = files, ["unreadable"] = Unreadable(scan) })
                {
                    Message = $"{files.Count} device description file(s) in the project; {missing} not in this machine's catalogue",
                    Meta = new JsonObject { ["timestamp"] = DateTime.Now, ["success"] = true, ["notInstalled"] = missing }
                };
            }
            catch (Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to list the device description files of '{projectPath}'");
            }
        }

        [McpServerTool(Name = "CheckGsdInstall"), Description("Check a device description file (GSDML or PROFIBUS GSD) before installing it in TIA Portal, e.g. one downloaded from a vendor or found in another project's AdditionalFiles/GSD: that it reads, that the pictures it names are next to it, whether it is already in the catalogue, and which other versions of the same device (same vendor and device id) are. Openness cannot install one, and a file copied into TIA Portal's folders is not compiled into the catalogue, so the answer gives the steps for TIA Portal's own dialog and the folder to choose there. After installing, FindGsdFiles shows installState Installed and FindCatalogEntries finds its devices. Reads files only.")]
        public static ResponseGsdFiles CheckGsdInstall(
            [Description("path: the device description file to install, e.g. 'C:/Users/me/Downloads/robot/GSDML-V2.31-UR-UR-20160505.xml'")] string path)
        {
            try
            {
                var catalogue = Siemens.GsdCatalogLocation.ForThisMachine();
                var installed = GsdScanner.Scan(new[] { new GsdFolder(catalogue.Shipped, true), new GsdFolder(catalogue.Installed, true) });
                var check = GsdInstallChecks.Check(path, catalogue, installed.Found);

                return new ResponseGsdFiles(GsdInstallCheckWriter.Write(check))
                {
                    Message = GsdInstallCheckWriter.Verdict(check),
                    Meta = new JsonObject { ["timestamp"] = DateTime.Now, ["success"] = true, ["installState"] = check.State.ToString() }
                };
            }
            catch (Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to check the device description '{path}'");
            }
        }

        private static ResponseGsdFiles DescribeFoundGsdFiles(IReadOnlyList<GsdFound> found, GsdScan scan, GsdCatalogFolders catalogue, string query)
        {
            var installations = GsdInstallations.Read(catalogue);
            var files = found.Select(file => GsdDescriptionWriter.Summary(file, installations.StateOf(file.Description.Source.FileName)));

            return new ResponseGsdFiles(new JsonObject { ["files"] = new JsonArray(files.ToArray<System.Text.Json.Nodes.JsonNode?>()), ["unreadable"] = Unreadable(scan) })
            {
                Message = scan.IsTruncated
                    ? $"{found.Count} device description file(s) match '{query}', but the search stopped at its limit before reading every folder; give a narrower folder"
                    : found.Count == GsdSearch.MaximumResults
                    ? $"The first {found.Count} device description files matching '{query}' of {scan.Found.Count} read; narrow the query"
                    : $"{found.Count} device description file(s) match '{query}' of {scan.Found.Count} read",
                Meta = new JsonObject { ["timestamp"] = DateTime.Now, ["success"] = true, ["unreadable"] = scan.Unreadable.Count, ["isTruncated"] = scan.IsTruncated }
            };
        }

        private static JsonArray Unreadable(GsdScan scan)
        {
            return new JsonArray(scan.Unreadable.Select(file => new JsonObject { ["path"] = file.Path, ["reason"] = file.Reason }).ToArray<System.Text.Json.Nodes.JsonNode?>());
        }

        private static string RequireFolder(string folder)
        {
            if (!Directory.Exists(folder))
            {
                throw new Siemens.PortalException(Siemens.PortalErrorCode.InvalidParams, $"No such folder: {folder}");
            }

            return folder;
        }
    }
}
