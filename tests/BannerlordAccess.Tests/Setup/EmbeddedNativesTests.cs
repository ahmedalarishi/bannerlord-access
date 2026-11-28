using System.IO;
using BannerlordAccess.Setup;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// Round 95 (the user's ask): the setup program is a single file. The speech
    /// libraries ride inside it and are unpacked before speech starts.
    /// </summary>
    public class EmbeddedNativesTests
    {
        [Fact]
        public void TheProgramCarriesTheSpeechLibraries_AndUnpacksThemOnce()
        {
            string directory = Path.Combine(Path.GetTempPath(), "BannerlordAccess-tests-" + Path.GetRandomFileName());
            try
            {
                Assert.Equal(directory, EmbeddedNatives.ExtractTo(directory, out string? error));
                Assert.Null(error);
                foreach (string name in EmbeddedNatives.FileNames)
                {
                    Assert.True(new FileInfo(Path.Combine(directory, name)).Length > 0, name);
                }

                // A second start leaves the unpacked copies alone.
                string tolk = Path.Combine(directory, "Tolk.dll");
                System.DateTime written = File.GetLastWriteTimeUtc(tolk).AddDays(-1);
                File.SetLastWriteTimeUtc(tolk, written);
                Assert.Equal(directory, EmbeddedNatives.ExtractTo(directory, out _));
                Assert.Equal(written, File.GetLastWriteTimeUtc(tolk));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }
            }
        }

        [Fact]
        public void TheProgramCarriesTolkAndTheNvdaClient_AndNothingElse()
        {
            // Round 104: the System Access client is no longer carried (the bundled build
            // had no license text). The program speaks through NVDA, JAWS or a Windows voice.
            Assert.Equal(new[] { "nvdaControllerClient64.dll", "Tolk.dll" }, EmbeddedNatives.FileNames);
        }

        [Fact]
        public void TheLibrariesLoadInDependencyOrder_TolkLast()
        {
            Assert.Equal("Tolk.dll", EmbeddedNatives.FileNames[EmbeddedNatives.FileNames.Length - 1]);
        }
    }
}
