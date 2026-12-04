namespace TiaMcpServer.Gsd
{
    /// <summary>The value one parameter holds in a record's bytes, and its text when it is a named value.</summary>
    public sealed class GsdParameterReading
    {
        /// <summary>Creates a reading.</summary>
        /// <param name="parameter">The parameter.</param>
        /// <param name="value">The number the bytes hold; <c>null</c> when its type is not decoded here.</param>
        /// <param name="text">The text of that value when the file names it, otherwise empty.</param>
        public GsdParameterReading(GsdParameter parameter, long? value, string text)
        {
            Parameter = parameter;
            Value = value;
            Text = text ?? string.Empty;
        }

        /// <summary>The parameter.</summary>
        public GsdParameter Parameter { get; }

        /// <summary>The number the bytes hold; <c>null</c> when its type is not decoded here.</summary>
        public long? Value { get; }

        /// <summary>The text of that value when the file names it, otherwise empty.</summary>
        public string Text { get; }
    }
}
