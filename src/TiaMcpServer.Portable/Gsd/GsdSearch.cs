using System;
using System.Collections.Generic;
using System.Linq;

namespace TiaMcpServer.Gsd
{
    /// <summary>Finding the right device description among those on disk, from what a person knows about the device.</summary>
    /// <remarks>
    /// A person knows a vendor, a product name or an order number, not a file name. Every word of the query must appear
    /// somewhere in the file (vendor, family, description, file name, or a head module's or module's name and order number),
    /// at the start of one of its words, case and spacing ignored, so "UR robot" and "6GK1 415" both work. The newest file of a device comes first: two dates of
    /// one GSDML are two versions, and a project wants the one it was made with or the latest.
    /// </remarks>
    public static class GsdSearch
    {
        /// <summary>The most files one search returns.</summary>
        public const int MaximumResults = 50;

        /// <summary>Returns the files every word of the query appears in, newest first.</summary>
        /// <param name="found">The files to search.</param>
        /// <param name="query">Words: a vendor, a product, an order number; empty returns everything.</param>
        /// <returns>The matching files.</returns>
        public static IReadOnlyList<GsdFound> Find(IEnumerable<GsdFound> found, string query)
        {
            var words = Normalize(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            return (found ?? Enumerable.Empty<GsdFound>())
                .Where(file => IsMatch(Normalize(Haystack(file)), words))
                .OrderBy(file => file.Description.Source.Vendor.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(file => file.Description.Source.Device.Family, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(file => file.Description.Source.VersionStamp, StringComparer.Ordinal)
                .Take(MaximumResults)
                .ToList();
        }

        /// <remarks>A word matches the start of a word of the file, so "UR" finds Universal Robots' "UR" but not "SECURITY".</remarks>
        private static bool IsMatch(string haystack, IEnumerable<string> words)
        {
            return words.All(word => haystack.IndexOf(" " + word, StringComparison.Ordinal) >= 0);
        }

        private static string Haystack(GsdFound file)
        {
            var source = file.Description.Source;
            var items = file.Description.AccessPoints.Concat(file.Description.Modules)
                .SelectMany(item => new[] { item.Identity.Name, item.Identity.OrderNumber });

            return string.Join(" ", new[] { source.FileName, source.Vendor.Name, source.Device.Family, source.Device.Description, source.Device.Id, source.Vendor.Id }.Concat(items));
        }

        private static string Normalize(string text)
        {
            var letters = (text ?? string.Empty).ToUpperInvariant().Select(character => char.IsLetterOrDigit(character) || character == '.' ? character : ' ').ToArray();

            return " " + string.Join(" ", new string(letters).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) + " ";
        }
    }
}
