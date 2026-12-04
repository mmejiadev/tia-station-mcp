using System.Collections.Generic;

namespace TiaMcpServer.Gsd
{
    /// <summary>What a parameter may hold: its default, its allowed values and the text of each named value.</summary>
    public sealed class GsdParameterValues
    {
        /// <summary>Creates the values of a parameter.</summary>
        /// <param name="defaultValue">The default, as the file writes it.</param>
        /// <param name="allowedValues">The allowed values, as the file writes them, e.g. <c>0 1 2 3</c> or <c>0..255</c>; empty when any value of the type is allowed.</param>
        /// <param name="choices">Each named value and its text, in the file's order.</param>
        /// <param name="isChangeable">False when the file marks it fixed.</param>
        public GsdParameterValues(string defaultValue, string allowedValues, IReadOnlyList<KeyValuePair<string, string>> choices, bool isChangeable)
        {
            DefaultValue = defaultValue ?? string.Empty;
            AllowedValues = allowedValues ?? string.Empty;
            Choices = choices ?? new List<KeyValuePair<string, string>>();
            IsChangeable = isChangeable;
        }

        /// <summary>The default, as the file writes it.</summary>
        public string DefaultValue { get; }

        /// <summary>The allowed values, as the file writes them; empty when any value of the type is allowed.</summary>
        public string AllowedValues { get; }

        /// <summary>Each named value (the key) and its text, in the file's order.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Choices { get; }

        /// <summary>False when the file marks the parameter fixed.</summary>
        public bool IsChangeable { get; }
    }
}
