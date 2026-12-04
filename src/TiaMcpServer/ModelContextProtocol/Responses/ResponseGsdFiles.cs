using System.Text.Json.Nodes;

namespace TiaMcpServer.ModelContextProtocol
{
    /// <summary>Device description files (GSDML and PROFIBUS GSD): those found, one described, or one item with its parameters.</summary>
    public sealed class ResponseGsdFiles : ResponseMessage
    {
        /// <summary>Creates the response.</summary>
        /// <param name="content">The files, as JSON.</param>
        public ResponseGsdFiles(JsonObject content)
        {
            Content = content;
        }

        /// <summary>The files.</summary>
        public JsonObject Content { get; }
    }
}
