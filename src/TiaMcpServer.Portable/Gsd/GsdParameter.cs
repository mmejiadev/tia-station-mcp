namespace TiaMcpServer.Gsd
{
    /// <summary>One parameter inside a parameter record of a device description, where it sits and what it may hold.</summary>
    public sealed class GsdParameter
    {
        /// <summary>Creates a parameter.</summary>
        /// <param name="name">Its text in the file's primary language.</param>
        /// <param name="position">Where it sits in the record and how wide it is.</param>
        /// <param name="values">Its default, its allowed values and the text of each named value.</param>
        public GsdParameter(string name, GsdParameterPosition position, GsdParameterValues values)
        {
            Name = name ?? string.Empty;
            Position = position;
            Values = values;
        }

        /// <summary>Its text in the file's primary language.</summary>
        public string Name { get; }

        /// <summary>Where it sits in the record and how wide it is.</summary>
        public GsdParameterPosition Position { get; }

        /// <summary>Its default, its allowed values and the text of each named value.</summary>
        public GsdParameterValues Values { get; }
    }
}
