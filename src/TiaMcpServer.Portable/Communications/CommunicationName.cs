using TiaMcpServer.Siemens;

namespace TiaMcpServer.Communications
{
    /// <summary>The name a generated communication's blocks are built from, e.g. <c>Line1</c> for <c>Line1_Send</c>.</summary>
    /// <remarks>
    /// It ends up inside generated SCL, so it is held to the narrowest rule that still names things well: an ASCII letter,
    /// then ASCII letters, digits and underscores, at most <see cref="MaximumLength"/> characters. Narrower than what TIA
    /// Portal accepts on purpose. A quote, a line break or a comment marker can never reach the source, so no input can
    /// close the block name and write code of its own; and letters that only look alike (a Cyrillic "а" for a Latin "a")
    /// cannot make two blocks that read the same and are not.
    /// </remarks>
    public sealed class CommunicationName
    {
        /// <summary>The longest name: short enough that every suffix the generators add keeps a block name readable.</summary>
        public const int MaximumLength = 40;

        private CommunicationName(string value)
        {
            Value = value;
        }

        /// <summary>The name.</summary>
        public string Value { get; }

        /// <summary>Checks a name.</summary>
        /// <param name="text">The name, e.g. <c>Line1</c>.</param>
        /// <param name="what">What it names, for the message, e.g. <c>name</c>.</param>
        /// <returns>The name.</returns>
        /// <exception cref="PortalException"><see cref="PortalErrorCode.InvalidParams"/> when it breaks the rule.</exception>
        public static CommunicationName Parse(string? text, string what)
        {
            if (string.IsNullOrEmpty(text) || text!.Length > MaximumLength || !IsAsciiLetter(text[0]) || !IsTail(text))
            {
                throw new PortalException(
                    PortalErrorCode.InvalidParams,
                    $"{what} must start with an ASCII letter and hold only ASCII letters, digits and underscores, at most "
                        + $"{MaximumLength} characters, e.g. Line1 or Press_To_Robot");
            }

            return new CommunicationName(text);
        }

        /// <summary>The name.</summary>
        /// <returns>The name.</returns>
        public override string ToString()
        {
            return Value;
        }

        private static bool IsTail(string text)
        {
            foreach (var character in text)
            {
                if (!IsAsciiLetter(character) && !(character >= '0' && character <= '9') && character != '_')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAsciiLetter(char character)
        {
            return (character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z');
        }
    }
}
