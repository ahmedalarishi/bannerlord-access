using System;
using System.IO;
using System.Security.Cryptography;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>What a download's checksum says: it matches, it differs, or none was published.</summary>
    public enum DownloadVerdict
    {
        Matches,
        Differs,
        NotPublished,
    }

    /// <summary>
    /// A download held against the SHA-256 that GitHub publishes for every file of a release
    /// (round 115). A file that differs is not installed. A file with no checksum is
    /// installed and said to be unchecked: GitHub has computed one for every file uploaded
    /// since 2025, so a missing one means its service changed, and nobody should be stuck
    /// for that. Another accessibility mod's installer does the same.
    /// </summary>
    public static class DownloadCheck
    {
        public static DownloadVerdict Verify(string file, string? expectedSha256)
        {
            if (string.IsNullOrWhiteSpace(expectedSha256))
            {
                return DownloadVerdict.NotPublished;
            }

            string actual;
            using (FileStream stream = File.OpenRead(file))
            using (SHA256 sha = SHA256.Create())
            {
                actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            }

            return string.Equals(actual, expectedSha256!.Trim(), StringComparison.OrdinalIgnoreCase)
                ? DownloadVerdict.Matches
                : DownloadVerdict.Differs;
        }
    }
}
