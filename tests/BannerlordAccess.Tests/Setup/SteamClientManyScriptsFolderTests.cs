using System;
using System.IO;
using System.Reflection;
using System.Text;
using BannerlordAccess.Setup.Core;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The setup program finds the game through Steam's library file when the library's
    /// folder is named in letters of several scripts (round 113). The file is text, and the
    /// library's path stands in it as text: read in the machine's own code page, a folder
    /// with letters outside that code page would not be found.
    ///
    /// What must make this test fail, tried once in a scratch clone: the library file read in
    /// the machine's own code page.
    /// </summary>
    public class SteamClientManyScriptsFolderTests
    {
        [Fact]
        public void The_game_is_found_in_a_library_whose_folder_is_named_in_many_scripts()
        {
            using (var folder = new ManyScriptsFolder("steam"))
            {
                string steam = Path.Combine(folder.Path, "Steam");
                string library = Path.Combine(folder.Path, "Library " + ManyScriptsFolder.Letters);
                string game = SteamLibraries.GameDirectory(library);

                Directory.CreateDirectory(Path.Combine(game, "bin", "Win64_Shipping_Client"));
                File.WriteAllText(Path.Combine(game, "bin", "Win64_Shipping_Client", "Bannerlord.exe"), string.Empty);

                // The file as Steam writes it: a path with its backslashes doubled, as UTF-8.
                string libraryFile = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + library.Replace("\\", "\\\\")
                    + "\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"" + SteamLibraries.BannerlordAppId + "\"\t\t\"1\"\n\t\t}\n\t}\n}\n";
                Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
                File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), libraryFile, new UTF8Encoding(false));

                Assert.Equal(game, FindGameDirectory(steam));
            }
        }

        /// <summary>
        /// The setup program's own method, called by name. Its class is not open to the tests:
        /// the setup program shares source files with the mod, and opening its internals
        /// would make those shared types exist twice here.
        /// </summary>
        private static string? FindGameDirectory(string steamPath)
        {
            Type client = typeof(SteamLibraries).Assembly.GetType("BannerlordAccess.Setup.SteamClient", throwOnError: true)!;
            MethodInfo find = client.GetMethod("FindGameDirectory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("SteamClient.FindGameDirectory is gone.");
            return (string?)find.Invoke(null, new object[] { steamPath });
        }
    }
}
