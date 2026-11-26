using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The update check reads GitHub's "latest release" JSON: the tag is the version,
    /// the first zip asset is the download. Versions compare numerically part by part,
    /// with or without a leading v.
    /// </summary>
    public class ReleaseFeedTests
    {
        private const string Json =
            "{\"tag_name\":\"v0.2.0\",\"name\":\"Round 80\",\"published_at\":\"2026-09-05T10:00:00Z\",\"assets\":[{\"name\":\"notes.txt\",\"browser_download_url\":\"https://x/notes.txt\",\"size\":10},{\"name\":\"BannerlordAccess-v0.2.0.zip\",\"browser_download_url\":\"https://x/BannerlordAccess-v0.2.0.zip\",\"size\":123456}]}";

        [Fact]
        public void ParsesTheTagAndTheZipAsset()
        {
            Release? release = ReleaseFeed.Parse(Json);

            Assert.NotNull(release);
            Assert.Equal("v0.2.0", release!.Tag);
            Assert.Equal("Round 80", release.Name);
            Assert.Equal("https://x/BannerlordAccess-v0.2.0.zip", release.ZipUrl);
            Assert.Equal("BannerlordAccess-v0.2.0.zip", release.ZipName);
        }

        /// <summary>
        /// Round 95 (the user's ask): the setup program is its own download beside the
        /// mod's package, so a release carries both and the feed tells them apart.
        /// </summary>
        [Fact]
        public void ParsesTheSetupProgramBesideTheModPackage()
        {
            Release? release = ReleaseFeed.Parse(
                "{\"tag_name\":\"v0.2.0\",\"assets\":["
                + "{\"name\":\"BannerlordAccess.Setup.exe\",\"browser_download_url\":\"https://x/BannerlordAccess.Setup.exe\"},"
                + "{\"name\":\"BannerlordAccess-v0.2.0.zip\",\"browser_download_url\":\"https://x/BannerlordAccess-v0.2.0.zip\"}]}");

            Assert.NotNull(release);
            Assert.Equal("https://x/BannerlordAccess-v0.2.0.zip", release!.ZipUrl);
            Assert.Equal("https://x/BannerlordAccess.Setup.exe", release.SetupUrl);
        }

        [Fact]
        public void AReleaseWithoutTheSetupProgramHasNone()
        {
            Assert.Null(ReleaseFeed.Parse(Json)!.SetupUrl);
        }

        [Fact]
        public void AReleaseWithoutAZipHasNoDownload()
        {
            Release? release = ReleaseFeed.Parse("{\"tag_name\":\"v0.3.0\",\"assets\":[]}");

            Assert.NotNull(release);
            Assert.Null(release!.ZipUrl);
        }

        [Fact]
        public void GarbageIsNotARelease()
        {
            Assert.Null(ReleaseFeed.Parse("<html>not json</html>"));
            Assert.Null(ReleaseFeed.Parse("{\"message\":\"Not Found\"}"));
        }

        [Theory]
        [InlineData("v0.2.0", "v0.1.0", 1)]
        [InlineData("v0.1.0", "0.1.0", 0)]
        [InlineData("v0.1.10", "v0.1.9", 1)]
        [InlineData("v1.4.8.119303", "v1.4.8", 1)]
        [InlineData("v0.1.0", "v0.2.0", -1)]
        public void VersionsCompareNumerically(string left, string right, int expectedSign)
        {
            int result = ReleaseFeed.CompareVersions(left, right);
            Assert.Equal(expectedSign, result == 0 ? 0 : (result > 0 ? 1 : -1));
        }
    }
}
