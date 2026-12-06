using ModelContextProtocol;
using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TiaMcpServer.History;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <remarks>Opening a project: from its folder, or from an archive retrieved first.</remarks>
    public static partial class McpServer
    {
        [McpServerTool(Name = "OpenProject"), Description("Open a TIA-Portal local project/session. A project (.apXX) made with an older TIA Portal is refused: OpenProjectWithUpgrade makes an upgraded copy.")]
        public static ResponseOpenProject OpenProject(
            [Description("path: defines the path where to the project/session")] string path)
        {
            // One Openness call at a time. See OpennessGate: two of them really do interleave.
            using var openness = TiaMcpServer.Siemens.OpennessGate.Enter();

            try
            {
                // get project extension
                string extension = Path.GetExtension(path).ToLowerInvariant();

                // use regex to check if extension is .ap\d+ or .als\d+
                if (!Regex.IsMatch(extension, @"^\.ap\d+$") &&
                    !Regex.IsMatch(extension, @"^\.als\d+$"))
                {
                    throw new McpException("Invalid project file extension. Use .apXX for projects or .alsXX for sessions, where XX=18,19,20,21,....", McpErrorCode.InvalidParams);
                }

                bool success = false;

                if (extension.StartsWith(".ap"))
                {
                    success = Portal.OpenProject(path);
                }
                if (extension.StartsWith(".als"))
                {
                    // A project open in somebody else's TIA Portal is theirs: only the server's own
                    // is closed to make room. See ProjectOpeningRule for the same rule on projects.
                    if (Portal.OwnsPortalProcess)
                    {
                        Portal.CloseProject();
                    }

                    success = Portal.OpenSession(path);
                }

                if (success)
                {
                    return new ResponseOpenProject
                    {
                        Message = RecordOpenProject(ProjectEvent.Opened, $"Project '{path}' opened in {Portal.AttachedProcess}"),
                        Meta = new JsonObject
                        {
                            ["timestamp"] = DateTime.Now,
                            ["success"] = true,
                            ["processId"] = Portal.AttachedProcess?.Id,
                            ["ownsProcess"] = Portal.OwnsPortalProcess
                        }
                    };
                }

                throw ProjectOpenFailures.Explain(Portal.IsConnected(), path);
            }
            catch (PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to open project '{path}'");
            }
            catch (Exception ex) when (ex is not McpException)
            {
                throw new McpException($"Unexpected error opening project '{path}': {ex.Message}", ex, McpErrorCode.InternalError);
            }
        }

        [McpServerTool(Name = "RetrieveProject"), Description("Retrieve a TIA-Portal project archive (.zapXX) of this TIA Portal's version into a directory and open it. One made with an older TIA Portal is refused: use RetrieveProjectWithUpgrade.")]
        public static ResponseRetrieveProject RetrieveProject(
            [Description("archivePath: full path of the .zapXX archive to retrieve")] string archivePath,
            [Description("targetDirectory: an empty or new directory to extract into; one holding anything is refused, so nothing is overwritten")] string targetDirectory)
        {
            // One Openness call at a time. See OpennessGate: two of them really do interleave.
            using var openness = TiaMcpServer.Siemens.OpennessGate.Enter();

            try
            {
                var projectPath = Portal.RetrieveProject(archivePath, targetDirectory);

                return new ResponseRetrieveProject(projectPath)
                {
                    Message = RecordOpenProject(ProjectEvent.Retrieved, $"Archive '{archivePath}' retrieved to '{projectPath}'"),
                    Meta = new JsonObject
                    {
                        ["timestamp"] = DateTime.Now,
                        ["success"] = true
                    }
                };
            }
            catch (TiaMcpServer.Siemens.PortalException pex)
            {
                throw ToMcpException(pex, $"Failed to retrieve archive '{archivePath}'");
            }
            catch (Exception ex) when (ex is not McpException)
            {
                throw new McpException($"Unexpected error retrieving archive '{archivePath}': {ex.Message}", ex, McpErrorCode.InternalError);
            }
        }
    }
}
