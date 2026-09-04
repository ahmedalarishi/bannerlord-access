using System;
using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// A position-keeping reader for Valve's KeyValues text format (the .vdf files Steam
    /// writes): quoted strings with backslash escapes, braces, and // comments. It
    /// yields tokens with their offsets so a caller can edit one value in place and
    /// leave every other byte of the file untouched.
    /// </summary>
    internal static class VdfScanner
    {
        internal enum TokenKind
        {
            Open,
            Close,
            Text,
        }

        internal readonly struct Token
        {
            public Token(TokenKind kind, string text, int start, int end)
            {
                Kind = kind;
                Text = text;
                Start = start;
                End = end;
            }

            public TokenKind Kind { get; }

            /// <summary>The unescaped value of a Text token.</summary>
            public string Text { get; }

            /// <summary>Offset of the first character (the opening quote for Text).</summary>
            public int Start { get; }

            /// <summary>Offset just past the last character (past the closing quote for Text).</summary>
            public int End { get; }
        }

        internal static List<Token> Tokenize(string text)
        {
            var tokens = new List<Token>();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
                {
                    while (i < text.Length && text[i] != '\n')
                    {
                        i++;
                    }

                    continue;
                }

                if (c == '{')
                {
                    tokens.Add(new Token(TokenKind.Open, "{", i, i + 1));
                    i++;
                    continue;
                }

                if (c == '}')
                {
                    tokens.Add(new Token(TokenKind.Close, "}", i, i + 1));
                    i++;
                    continue;
                }

                if (c == '"')
                {
                    int start = i;
                    i++;
                    var value = new StringBuilder();
                    while (i < text.Length && text[i] != '"')
                    {
                        if (text[i] == '\\' && i + 1 < text.Length)
                        {
                            char next = text[i + 1];
                            value.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                            i += 2;
                            continue;
                        }

                        value.Append(text[i]);
                        i++;
                    }

                    i = Math.Min(i + 1, text.Length); // past the closing quote
                    tokens.Add(new Token(TokenKind.Text, value.ToString(), start, i));
                    continue;
                }

                // Unquoted bare word (Steam writes none, but tolerate them).
                int wordStart = i;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] != '{' && text[i] != '}')
                {
                    i++;
                }

                tokens.Add(new Token(TokenKind.Text, text.Substring(wordStart, i - wordStart), wordStart, i));
            }

            return tokens;
        }

        /// <summary>Steam's own escaping for a quoted value: backslash and double quote.</summary>
        internal static string Quote(string value)
        {
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        /// <summary>
        /// Walks a key path of nested blocks from the document root. On success, the
        /// indices of the block's Open and matching Close tokens.
        /// </summary>
        internal static bool TryFindBlock(List<Token> tokens, IReadOnlyList<string> path, out int openIndex, out int closeIndex)
        {
            openIndex = -1;
            closeIndex = -1;
            int searchFrom = 0;
            int searchTo = tokens.Count;
            foreach (string key in path)
            {
                if (!TryFindChildBlock(tokens, searchFrom, searchTo, key, out openIndex, out closeIndex))
                {
                    return false;
                }

                searchFrom = openIndex + 1;
                searchTo = closeIndex;
            }

            return true;
        }

        /// <summary>
        /// Within tokens[from, to), the direct child block named key: a Text token
        /// followed by Open, at nesting depth zero relative to the range.
        /// </summary>
        internal static bool TryFindChildBlock(List<Token> tokens, int from, int to, string key, out int openIndex, out int closeIndex)
        {
            openIndex = -1;
            closeIndex = -1;
            int depth = 0;
            for (int i = from; i < to; i++)
            {
                Token token = tokens[i];
                if (token.Kind == TokenKind.Open)
                {
                    depth++;
                    continue;
                }

                if (token.Kind == TokenKind.Close)
                {
                    depth--;
                    continue;
                }

                if (depth != 0 || i + 1 >= to || tokens[i + 1].Kind != TokenKind.Open
                    || !string.Equals(token.Text, key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                openIndex = i + 1;
                closeIndex = MatchingClose(tokens, openIndex);
                return closeIndex >= 0;
            }

            return false;
        }

        /// <summary>Within a block (tokens strictly between open and close), the direct child value named key.</summary>
        internal static bool TryFindChildValue(List<Token> tokens, int openIndex, int closeIndex, string key, out int keyIndex, out int valueIndex)
        {
            keyIndex = -1;
            valueIndex = -1;
            int depth = 0;
            for (int i = openIndex + 1; i < closeIndex; i++)
            {
                Token token = tokens[i];
                if (token.Kind == TokenKind.Open)
                {
                    depth++;
                    continue;
                }

                if (token.Kind == TokenKind.Close)
                {
                    depth--;
                    continue;
                }

                if (depth == 0 && i + 1 < closeIndex && tokens[i + 1].Kind == TokenKind.Text
                    && string.Equals(token.Text, key, StringComparison.OrdinalIgnoreCase))
                {
                    keyIndex = i;
                    valueIndex = i + 1;
                    return true;
                }

                if (depth == 0 && i + 1 < closeIndex && tokens[i + 1].Kind == TokenKind.Text)
                {
                    i++; // skip the value of another pair
                }
            }

            return false;
        }

        private static int MatchingClose(List<Token> tokens, int openIndex)
        {
            int depth = 0;
            for (int i = openIndex; i < tokens.Count; i++)
            {
                if (tokens[i].Kind == TokenKind.Open)
                {
                    depth++;
                }
                else if (tokens[i].Kind == TokenKind.Close)
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }
    }
}
