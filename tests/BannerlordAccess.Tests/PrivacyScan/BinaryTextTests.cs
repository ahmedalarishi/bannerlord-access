using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// A build writes folder paths into programs and debug files as single bytes and as the
    /// two-byte characters of .NET strings; a search that reads only one of them misses the other.
    /// </summary>
    public class BinaryTextTests
    {
        private static readonly TextScanner Scanner = new TextScanner(RuleCatalog.Standard);

        /// <summary>Bytes no text is made of, the same on every run.</summary>
        private static byte[] Noise(int length, int seed)
        {
            var bytes = new byte[length];
            new Random(seed).NextBytes(bytes);
            return bytes;
        }

        private static byte[] Join(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

        private static List<string> RulesIn(byte[] bytes)
        {
            return Scanner.ScanText(BinaryText.ExtractStrings(bytes), "a binary").Select(h => h.Hit.Rule.Id).Distinct().ToList();
        }

        [Fact]
        public void TextIsText_AndAZeroByteMakesAFileBinary()
        {
            Assert.False(BinaryText.LooksBinary(Encoding.UTF8.GetBytes("plain text\r\nwith two lines")));
            Assert.True(BinaryText.LooksBinary(Join(Encoding.UTF8.GetBytes("MZ"), new byte[] { 0, 3, 0 }, Noise(64, 1))));
            Assert.False(BinaryText.LooksBinary(new byte[0]));
        }

        [Fact]
        public void TwoByteTextWithItsMarkIsText_AndDecodes()
        {
            byte[] file = Join(new byte[] { 0xFF, 0xFE }, Encoding.Unicode.GetBytes("line one\nline two"));

            Assert.False(BinaryText.LooksBinary(file));
            Assert.Equal("line one\nline two", BinaryText.DecodeText(file));
        }

        [Fact]
        public void TheUtf8MarkIsNotPartOfTheText()
        {
            byte[] file = Join(new byte[] { 0xEF, 0xBB, 0xBF }, Encoding.UTF8.GetBytes("# Title"));

            Assert.Equal("# Title", BinaryText.DecodeText(file));
        }

        [Fact]
        public void ASingleBytePathInsideABinaryIsFound()
        {
            byte[] file = Join(Noise(300, 2), new byte[] { 0 }, Encoding.UTF8.GetBytes(Sample.Profile("Leopold", "src", "app.pdb")), new byte[] { 0 }, Noise(300, 3));

            Assert.Contains("account-folder", RulesIn(file));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void ATwoBytePathInsideABinaryIsFound_AtEvenAndOddOffsets(int padding)
        {
            byte[] file = Join(
                Noise(200 + padding, 4),
                new byte[] { 0, 0, 0 },
                Encoding.Unicode.GetBytes(Sample.Profile("Leopold", "src")),
                new byte[] { 0, 0 },
                Noise(200, 5));

            Assert.Contains("account-folder", RulesIn(file));
        }

        [Fact]
        public void AFolderNameInAnotherScriptSurvivesInsideABinary()
        {
            // A Documents folder under a localized name, as a build path carries it.
            string path = Sample.Profile("Leopold", "One" + "Drive", "Ωμέγα", "project");
            byte[] file = Join(Noise(100, 6), new byte[] { 0 }, Encoding.UTF8.GetBytes(path), new byte[] { 0 }, Noise(100, 7));

            string text = BinaryText.ExtractStrings(file);

            Assert.Contains(path, text);
            Assert.Contains("cloud-folder", RulesIn(file));
        }

        [Fact]
        public void NoiseAloneRaisesNothing()
        {
            Assert.Empty(RulesIn(Noise(200000, 8)));
        }
    }
}
