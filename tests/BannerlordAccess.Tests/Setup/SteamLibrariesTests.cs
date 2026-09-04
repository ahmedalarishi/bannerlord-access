using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// Where the game is: Steam's libraryfolders.vdf lists every library with the app
    /// ids installed in it. The setup program finds the library holding Bannerlord's
    /// app id (261550) without asking the user for a path.
    /// </summary>
    public class SteamLibrariesTests
    {
        private const string Sample = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t\t\"label\"\t\t\"\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"228980\"\t\t\"236997391\"\n\t\t}\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"E:\\\\Games\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"261550\"\t\t\"63974167062\"\n\t\t\t\"1234\"\t\t\"1\"\n\t\t}\n\t}\n}\n";

        [Fact]
        public void ListsEveryLibraryPathWithEscapesResolved()
        {
            Assert.Equal(
                new[] { @"C:\Program Files (x86)\Steam", @"E:\Games" },
                SteamLibraries.LibraryPaths(Sample));
        }

        [Fact]
        public void FindsTheLibraryThatHoldsTheApp()
        {
            Assert.Equal(@"E:\Games", SteamLibraries.FindLibraryForApp(Sample, "261550"));
            Assert.Equal(@"C:\Program Files (x86)\Steam", SteamLibraries.FindLibraryForApp(Sample, "228980"));
            Assert.Null(SteamLibraries.FindLibraryForApp(Sample, "999"));
        }

        [Fact]
        public void TheGameFolderHangsOffTheLibrary()
        {
            Assert.Equal(
                @"E:\Games\steamapps\common\Mount & Blade II Bannerlord",
                SteamLibraries.GameDirectory(@"E:\Games"));
        }
    }
}
