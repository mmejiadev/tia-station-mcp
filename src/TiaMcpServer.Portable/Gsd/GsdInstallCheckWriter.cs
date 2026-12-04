using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>Writes a <see cref="GsdInstallCheck"/> as the JSON <c>CheckGsdInstall</c> returns, with the steps to install.</summary>
    /// <remarks>The steps are TIA Portal V21's own, from its help page "Installing the GSD file".</remarks>
    public static class GsdInstallCheckWriter
    {
        private const string ProfibusOverwrites = "TIA Portal overwrites an installed PROFIBUS GSD of the same name, and projects whose slaves use the old one are affected (TIA Portal help, 'GSD file not available in the TIA Portal').";

        /// <summary>The check as JSON.</summary>
        /// <param name="check">The check.</param>
        /// <returns>The JSON.</returns>
        public static JsonObject Write(GsdInstallCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var missing = check.Pictures.Where(picture => !picture.IsPresent).Select(picture => picture.Name).ToList();
            var written = GsdDescriptionWriter.Summary(check.File, check.State);
            written["pictures"] = new JsonArray(check.Pictures.Select(picture => new JsonObject { ["name"] = picture.Name, ["path"] = picture.Path }).ToArray<JsonNode?>());
            written["missingPictures"] = new JsonArray(missing.Select(name => JsonValue.Create(name)).ToArray<JsonNode?>());
            written["otherVersions"] = new JsonArray(check.OtherVersions.Select(other => new JsonObject { ["file"] = other.Description.Source.FileName, ["version"] = other.Description.Source.VersionStamp }).ToArray<JsonNode?>());
            written["steps"] = Steps(check);

            return written;
        }

        /// <summary>One line saying whether to install and what to watch for.</summary>
        /// <param name="check">The check.</param>
        /// <returns>The line.</returns>
        public static string Verdict(GsdInstallCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var name = check.File.Description.Source.FileName;
            var missing = check.Pictures.Count(picture => !picture.IsPresent);

            return check.State switch
            {
                GsdInstallState.Installed => $"'{name}' is already installed: its devices are in the catalogue",
                GsdInstallState.Shipped => $"'{name}' ships with TIA Portal: nothing to install",
                GsdInstallState.Unverified => $"'{name}' is in the catalogue's folder, but whether TIA Portal compiled it is not known: look for its slave with FindCatalogEntries before installing again",
                GsdInstallState.NotInstalled or GsdInstallState.CopiedNotCompiled => missing == 0
                    ? $"'{name}' reads and can be installed; follow the steps"
                    : $"'{name}' reads, but {missing} picture(s) it names are not next to it: the catalogue will show no picture for them",
                _ => throw new PortalException(PortalErrorCode.InvalidState, $"Unrecognised install state: {check.State}")
            };
        }

        private static JsonArray Steps(GsdInstallCheck check)
        {
            if (check.State == GsdInstallState.Installed || check.State == GsdInstallState.Shipped || check.State == GsdInstallState.Unverified)
            {
                return new JsonArray();
            }

            var steps = new JsonArray(
                "Close the hardware and network editor (TIA Portal requires it).",
                "Options > Manage general station description files (GSD).",
                $"In 'Installed GSDs', choose the source folder: {Path.GetDirectoryName(Path.GetFullPath(check.File.Path))}",
                $"Tick '{check.File.Description.Source.FileName}' and click Install, then Close.",
                "Check with FindGsdFiles (installState Installed) and FindCatalogEntries.");

            if (check.File.Description.Source.Protocol == GsdProtocol.Profibus)
            {
                steps.Add(ProfibusOverwrites);
            }

            return steps;
        }
    }
}
