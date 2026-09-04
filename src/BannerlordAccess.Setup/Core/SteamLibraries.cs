using System.Collections.Generic;
using System.IO;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// Reads Steam's steamapps\libraryfolders.vdf: every library's path and the app
    /// ids installed in it. Bannerlord is app 261550; its folder is
    /// {library}\steamapps\common\Mount &amp; Blade II Bannerlord.
    /// </summary>
    public static class SteamLibraries
    {
        public const string BannerlordAppId = "261550";

        public const string BannerlordFolderName = "Mount & Blade II Bannerlord";

        public static IReadOnlyList<string> LibraryPaths(string vdfText)
        {
            var paths = new List<string>();
            List<VdfScanner.Token> tokens = VdfScanner.Tokenize(vdfText);
            if (!VdfScanner.TryFindBlock(tokens, new[] { "libraryfolders" }, out int open, out int close))
            {
                return paths;
            }

            foreach ((int libraryOpen, int libraryClose) in ChildBlocks(tokens, open, close))
            {
                if (VdfScanner.TryFindChildValue(tokens, libraryOpen, libraryClose, "path", out _, out int valueIndex))
                {
                    paths.Add(tokens[valueIndex].Text);
                }
            }

            return paths;
        }

        /// <summary>The library whose apps block lists the app, or null.</summary>
        public static string? FindLibraryForApp(string vdfText, string appId)
        {
            List<VdfScanner.Token> tokens = VdfScanner.Tokenize(vdfText);
            if (!VdfScanner.TryFindBlock(tokens, new[] { "libraryfolders" }, out int open, out int close))
            {
                return null;
            }

            foreach ((int libraryOpen, int libraryClose) in ChildBlocks(tokens, open, close))
            {
                if (!VdfScanner.TryFindChildBlock(tokens, libraryOpen + 1, libraryClose, "apps", out int appsOpen, out int appsClose))
                {
                    continue;
                }

                if (VdfScanner.TryFindChildValue(tokens, appsOpen, appsClose, appId, out _, out _)
                    && VdfScanner.TryFindChildValue(tokens, libraryOpen, libraryClose, "path", out _, out int pathIndex))
                {
                    return tokens[pathIndex].Text;
                }
            }

            return null;
        }

        public static string GameDirectory(string libraryPath)
        {
            return Path.Combine(libraryPath, "steamapps", "common", BannerlordFolderName);
        }

        private static IEnumerable<(int Open, int Close)> ChildBlocks(List<VdfScanner.Token> tokens, int open, int close)
        {
            int depth = 0;
            for (int i = open + 1; i < close; i++)
            {
                VdfScanner.Token token = tokens[i];
                if (token.Kind == VdfScanner.TokenKind.Open)
                {
                    if (depth == 0)
                    {
                        int blockClose = i;
                        int inner = 0;
                        for (int j = i; j < close; j++)
                        {
                            if (tokens[j].Kind == VdfScanner.TokenKind.Open)
                            {
                                inner++;
                            }
                            else if (tokens[j].Kind == VdfScanner.TokenKind.Close)
                            {
                                inner--;
                                if (inner == 0)
                                {
                                    blockClose = j;
                                    break;
                                }
                            }
                        }

                        yield return (i, blockClose);
                        i = blockClose;
                        continue;
                    }

                    depth++;
                }
                else if (token.Kind == VdfScanner.TokenKind.Close)
                {
                    depth--;
                }
            }
        }
    }
}
