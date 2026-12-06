using System.Globalization;
using System.Linq;

namespace TiaMcpServer.Siemens
{
    /// <summary>Makes text that comes from a project safe to put in one line of an answer.</summary>
    /// <remarks>
    /// Block names, comments, device names, addresses and TSAPs are written by whoever made the project, and nobody here
    /// vouches for them. An answer that quotes them line by line - compiler messages, the connection list - is read by a
    /// program as well as a person, so a line break inside one would let the project write lines of its own into the
    /// answer: an "Error:" line a fix loop then tries to fix, or a connection that does not exist. Every control character,
    /// line or paragraph separator and invisible format character becomes a space, so what was one value stays one line.
    /// </remarks>
    public static class ProjectText
    {
        /// <summary>Writes the text with every control, line-separator and format character as a space.</summary>
        /// <param name="text">The text from the project; null reads as empty.</param>
        /// <returns>The same text on one line.</returns>
        public static string MakeOneLine(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return new string(text.Select(character => IsLineBreaking(character) ? ' ' : character).ToArray());
        }

        // Not only control characters: U+2028 and U+2029 are line breaks to JSON readers, JavaScript and many renderers,
        // and format characters (right-to-left override, zero-width joiners) let a line read differently from what it holds.
        private static bool IsLineBreaking(char character)
        {
            if (char.IsControl(character))
            {
                return true;
            }

            var category = CharUnicodeInfo.GetUnicodeCategory(character);

            return category == UnicodeCategory.LineSeparator
                || category == UnicodeCategory.ParagraphSeparator
                || category == UnicodeCategory.Format;
        }
    }
}
