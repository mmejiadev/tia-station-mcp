using System;
using System.IO;
using System.Security;
using TiaMcpServer.Siemens;

namespace TiaMcpServer.Gsd
{
    /// <summary>Turns what the file system throws into the error model, so a caller is told why a path failed.</summary>
    /// <remarks>
    /// The MCP layer only reports a <see cref="PortalException"/> with its message; anything else reaches the client as
    /// "An error occurred" and nothing more. A path the caller wrote wrong is validation; a file that exists and cannot be
    /// read is an operation failure.
    /// </remarks>
    internal static class GsdFileAccess
    {
        public static T Run<T>(string path, Func<T> action)
        {
            try
            {
                return action();
            }
            catch (Exception failure) when (failure is ArgumentException || failure is NotSupportedException || failure is PathTooLongException)
            {
                throw new PortalException(PortalErrorCode.InvalidParams, $"'{path}' is not a valid path: {failure.Message}", null, failure);
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException || failure is SecurityException)
            {
                throw new PortalException(PortalErrorCode.ExportFailed, $"'{path}' could not be read: {failure.Message}", null, failure);
            }
        }
    }
}
