using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The setup program checks each download against the SHA-256 that GitHub publishes for
    /// every file of a release (round 115). A file that does not match is not installed. A
    /// file GitHub sent no checksum for is installed, and the setup program says it could
    /// not be checked: GitHub has computed one for every file uploaded since 2025, so that
    /// would mean its service changed, and nobody should be stuck for it. Another
    /// accessibility mod's installer does the same.
    /// </summary>
    public sealed class DownloadCheckTests : IDisposable
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), "bannerlord-access-download-" + Guid.NewGuid().ToString("N"));

        public DownloadCheckTests()
        {
            File.WriteAllText(_file, "the downloaded package", new UTF8Encoding(false));
        }

        public void Dispose()
        {
            File.Delete(_file);
        }

        private string ActualSha256()
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(_file))).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        [Fact]
        public void A_download_that_matches_its_checksum_passes()
        {
            Assert.Equal(DownloadVerdict.Matches, DownloadCheck.Verify(_file, ActualSha256()));
            Assert.Equal(DownloadVerdict.Matches, DownloadCheck.Verify(_file, ActualSha256().ToUpperInvariant()));
        }

        [Fact]
        public void A_download_that_differs_from_its_checksum_is_refused()
        {
            string other = new string('0', 64);

            Assert.Equal(DownloadVerdict.Differs, DownloadCheck.Verify(_file, other));
        }

        [Fact]
        public void A_download_without_a_checksum_is_said_to_be_unchecked()
        {
            Assert.Equal(DownloadVerdict.NotPublished, DownloadCheck.Verify(_file, null));
        }

        [Fact]
        public void The_feed_carries_each_files_checksum_as_github_writes_it()
        {
            Release? release = ReleaseFeed.Parse(
                "{\"tag_name\":\"v0.2.0\",\"assets\":["
                + "{\"name\":\"BannerlordAccess.Setup.exe\",\"browser_download_url\":\"https://x/BannerlordAccess.Setup.exe\",\"digest\":\"sha256:AB12cd\"},"
                + "{\"name\":\"BannerlordAccess-v0.2.0.zip\",\"browser_download_url\":\"https://x/BannerlordAccess-v0.2.0.zip\",\"digest\":\"sha256:ef34\"}]}");

            Assert.Equal("ef34", release!.ZipSha256);
            Assert.Equal("ab12cd", release.SetupSha256);
        }

        [Theory]
        [InlineData("null")]
        [InlineData("\"\"")]
        [InlineData("\"md5:ab12\"")]
        public void A_file_without_a_sha256_checksum_has_none(string digest)
        {
            Release? release = ReleaseFeed.Parse(
                "{\"tag_name\":\"v0.2.0\",\"assets\":[{\"name\":\"BannerlordAccess-v0.2.0.zip\",\"browser_download_url\":\"https://x/a.zip\",\"digest\":" + digest + "}]}");

            Assert.Null(release!.ZipSha256);
        }
    }
}
