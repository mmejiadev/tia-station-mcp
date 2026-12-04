using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>What is known about a device description file before TIA Portal installs it.</summary>
    public sealed class GsdInstallCheck
    {
        /// <summary>Creates the check.</summary>
        /// <param name="file">The file checked.</param>
        /// <param name="state">Whether it is already in the catalogue.</param>
        /// <param name="pictures">The pictures it names, with whether each was found next to it.</param>
        /// <param name="otherVersions">Other files for the same vendor and device that are in the catalogue.</param>
        public GsdInstallCheck(GsdFound file, GsdInstallState state, IReadOnlyList<GsdPicture> pictures, IReadOnlyList<GsdFound> otherVersions)
        {
            File = file;
            State = state;
            Pictures = pictures ?? System.Array.Empty<GsdPicture>();
            OtherVersions = otherVersions ?? System.Array.Empty<GsdFound>();
        }

        /// <summary>The file checked.</summary>
        public GsdFound File { get; }

        /// <summary>Whether it is already in the catalogue.</summary>
        public GsdInstallState State { get; }

        /// <summary>The pictures it names.</summary>
        public IReadOnlyList<GsdPicture> Pictures { get; }

        /// <summary>Other files for the same vendor and device in the catalogue, i.e. other revisions of this device.</summary>
        public IReadOnlyList<GsdFound> OtherVersions { get; }
    }
}
