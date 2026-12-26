using System.Collections.Generic;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>A file of checksums names the files beside it, and has to fit them after they were rewritten.</summary>
    public sealed class ChecksumFileTests
    {
        // The sums of "abc" and of an empty file, as the standard's own examples give them.
        private const string OfAbc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        private const string OfNothing = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

        private static readonly string Old = new string('1', 64);

        private static string Renewed(string text)
        {
            var beside = new Dictionary<string, byte[]> { ["a.md"] = Encoding.ASCII.GetBytes("abc"), ["b é.md"] = new byte[0] };
            byte[] result = ChecksumFile.Renew(Encoding.UTF8.GetBytes(text), name => beside.TryGetValue(name, out byte[]? content) ? content : null);
            return Encoding.UTF8.GetString(result);
        }

        [Fact]
        public void Each_line_gets_the_sum_of_the_file_that_it_names()
        {
            Assert.Equal(
                OfAbc + "  a.md\n" + OfNothing + "  b é.md\r\n" + OfAbc + "  a.md",
                Renewed(Old + "  a.md\n" + Old + "  b é.md\r\n" + OfAbc + "  a.md"));
        }

        [Fact]
        public void A_line_of_another_kind_stays()
        {
            string text = "# sums\n\n" + Old + " a.md\n" + Old.Substring(1) + "  a.md\n x" + Old + "  a.md\n";

            Assert.Equal(text, Renewed(text));
        }

        [Fact]
        public void A_file_that_is_not_there_is_said()
        {
            GitException problem = Assert.Throws<GitException>(() => Renewed(Old + "  gone.md\n"));

            Assert.Contains("gone.md", problem.Message);
        }
    }
}
