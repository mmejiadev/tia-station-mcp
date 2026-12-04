using System.IO;
using System.Linq;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>The folder where a TIA Portal project keeps the device description files it uses.</summary>
    /// <remarks>
    /// "GSD files are always saved together with the project" (TIA Portal V21 help, "Installing the GSD file"). Seen on this
    /// machine, 2026-12-04: <c>&lt;project folder&gt;\AdditionalFiles\GSD</c> holds the GSDML files and their pictures, flat and
    /// in lower case. A project copied to another machine carries them, which is how the same device reaches several projects.
    /// </remarks>
    public static class ProjectGsdFolder
    {
        /// <summary>The folder inside a project folder.</summary>
        /// <param name="projectPath">The project folder, or its <c>.ap21</c> (any <c>.ap*</c>) file.</param>
        /// <returns>The project's <c>AdditionalFiles\GSD</c> folder; it may not exist.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when the path is neither a project folder nor a project file.</exception>
        public static string Of(string projectPath)
        {
            return GsdFileAccess.Run(projectPath, () => Find(projectPath));
        }

        private static string Find(string projectPath)
        {
            if (string.IsNullOrWhiteSpace(projectPath) || projectPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{projectPath}' is not a TIA Portal project folder or project file");
            }

            var path = Path.GetFullPath(projectPath.Trim());
            var folder = File.Exists(path) && Path.GetExtension(path).StartsWith(".ap", System.StringComparison.OrdinalIgnoreCase)
                ? Path.GetDirectoryName(path) ?? string.Empty
                : path;

            if (!Directory.Exists(folder) || !Directory.EnumerateFiles(folder, "*.ap*", SearchOption.TopDirectoryOnly).Any())
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{projectPath}' is not a TIA Portal project folder or project file");
            }

            return Path.Combine(folder, "AdditionalFiles", "GSD");
        }
    }
}
