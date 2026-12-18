namespace BannerlordAccess.Services
{
    /// <summary>
    /// The name of each sign a keyboard types, for a sign said alone, as a typed or deleted
    /// character (round 150). NVDA keeps many signs quiet at its default level of punctuation:
    /// a typed backslash was heard as nothing, by the field log. The names are whole words,
    /// as the mod's first six were.
    /// </summary>
    internal static class SignWords
    {
        /// <summary>The sign's name, or null for a letter, a digit or any other character that speaks as itself.</summary>
        internal static string? Of(char sign) => sign switch
        {
            ' ' => "space",
            '!' => "exclamation mark",
            '"' => "quote",
            '#' => "number sign",
            '$' => "dollar",
            '%' => "percent",
            '&' => "ampersand",
            '\'' => "apostrophe",
            '(' => "left paren",
            ')' => "right paren",
            '*' => "star",
            '+' => "plus",
            ',' => "comma",
            '-' => "dash",
            '.' => "period",
            '/' => "slash",
            ':' => "colon",
            ';' => "semicolon",
            '<' => "less than",
            '=' => "equals",
            '>' => "greater than",
            '?' => "question mark",
            '@' => "at",
            '[' => "left bracket",
            '\\' => "backslash",
            ']' => "right bracket",
            '^' => "caret",
            '_' => "underscore",
            '`' => "grave",
            '{' => "left brace",
            '|' => "bar",
            '}' => "right brace",
            '~' => "tilde",
            _ => null,
        };
    }
}
