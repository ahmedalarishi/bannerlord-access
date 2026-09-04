using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// The one edit the setup program makes to Steam: a game's LaunchOptions value in
    /// userdata\{account}\config\localconfig.vdf, under
    /// UserLocalConfigStore/Software/Valve/Steam/apps/{appId}. The value is replaced in
    /// place, added when the key is missing, and the app block is created when Steam
    /// never wrote one; everything else in the file is preserved byte for byte. Steam
    /// must be closed while the file is written, since it rewrites the file on exit.
    /// </summary>
    public static class SteamLocalConfig
    {
        public const string LaunchOptionsKey = "LaunchOptions";

        private static readonly string[] AppsPath = { "UserLocalConfigStore", "Software", "Valve", "Steam", "apps" };

        public static string? GetLaunchOptions(string vdfText, string appId)
        {
            List<VdfScanner.Token> tokens = VdfScanner.Tokenize(vdfText);
            if (!VdfScanner.TryFindBlock(tokens, AppPath(appId), out int open, out int close))
            {
                return null;
            }

            return VdfScanner.TryFindChildValue(tokens, open, close, LaunchOptionsKey, out _, out int valueIndex)
                ? tokens[valueIndex].Text
                : null;
        }

        public static string SetLaunchOptions(string vdfText, string appId, string launchOptions)
        {
            List<VdfScanner.Token> tokens = VdfScanner.Tokenize(vdfText);
            string quoted = VdfScanner.Quote(launchOptions);

            if (VdfScanner.TryFindBlock(tokens, AppPath(appId), out int open, out int close))
            {
                if (VdfScanner.TryFindChildValue(tokens, open, close, LaunchOptionsKey, out _, out int valueIndex))
                {
                    VdfScanner.Token value = tokens[valueIndex];
                    return vdfText.Substring(0, value.Start) + quoted + vdfText.Substring(value.End);
                }

                // Add the key as the block's first line, indented like its siblings.
                string indent = IndentAfter(vdfText, tokens[open].End);
                string line = "\n" + indent + "\"" + LaunchOptionsKey + "\"\t\t" + quoted;
                int insertAt = tokens[open].End;
                return vdfText.Substring(0, insertAt) + line + vdfText.Substring(insertAt);
            }

            if (!VdfScanner.TryFindBlock(tokens, AppsPath, out int appsOpen, out int appsClose))
            {
                // No apps block at all: Steam would rebuild the structure; refuse to guess it.
                throw new System.InvalidOperationException("localconfig.vdf has no Software/Valve/Steam/apps block.");
            }

            string blockIndent = IndentAfter(vdfText, tokens[appsOpen].End);
            var block = new StringBuilder();
            block.Append('\n').Append(blockIndent).Append('"').Append(appId).Append('"');
            block.Append('\n').Append(blockIndent).Append('{');
            block.Append('\n').Append(blockIndent).Append('\t').Append('"').Append(LaunchOptionsKey).Append("\"\t\t").Append(quoted);
            block.Append('\n').Append(blockIndent).Append('}');
            int at = tokens[appsOpen].End;
            return vdfText.Substring(0, at) + block + vdfText.Substring(at);
        }

        private static string[] AppPath(string appId)
        {
            var path = new string[AppsPath.Length + 1];
            AppsPath.CopyTo(path, 0);
            path[AppsPath.Length] = appId;
            return path;
        }

        /// <summary>The indentation of the first line after an opening brace, or one tab more than the brace's line.</summary>
        private static string IndentAfter(string text, int offset)
        {
            int lineStart = text.IndexOf('\n', offset);
            if (lineStart >= 0)
            {
                int i = lineStart + 1;
                var indent = new StringBuilder();
                while (i < text.Length && (text[i] == '\t' || text[i] == ' '))
                {
                    indent.Append(text[i]);
                    i++;
                }

                if (indent.Length > 0)
                {
                    return indent.ToString();
                }
            }

            // The brace's own indentation plus one tab.
            int braceLineStart = text.LastIndexOf('\n', System.Math.Max(0, offset - 1)) + 1;
            var braceIndent = new StringBuilder();
            for (int i = braceLineStart; i < text.Length && (text[i] == '\t' || text[i] == ' '); i++)
            {
                braceIndent.Append(text[i]);
            }

            return braceIndent + "\t";
        }
    }
}
