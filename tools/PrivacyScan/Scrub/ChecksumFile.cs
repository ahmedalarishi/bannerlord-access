using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>
    /// A file of checksums, as sha256sum writes it: on each line 64 hex digits, two spaces and the
    /// name of a file beside it. Where a rewrite changes those files, their sums have to follow.
    /// </summary>
    public static class ChecksumFile
    {
        private static readonly Regex Sum = new Regex(@"^[0-9a-f]{64}(?=  ([^\r\n]+))", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>The same text, with the sums of the files as they are now.</summary>
        /// <param name="beside">The content of a file in the same folder; null where there is none of that name.</param>
        public static byte[] Renew(byte[] content, Func<string, byte[]?> beside)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return Encoding.UTF8.GetBytes(Sum.Replace(Encoding.UTF8.GetString(content), line =>
                {
                    string name = line.Groups[1].Value;
                    byte[] file = beside(name) ?? throw new GitException("A file of checksums names " + name + ", which is not beside it.");
                    return string.Concat(sha.ComputeHash(file).Select(b => b.ToString("x2")));
                }));
            }
        }
    }
}
