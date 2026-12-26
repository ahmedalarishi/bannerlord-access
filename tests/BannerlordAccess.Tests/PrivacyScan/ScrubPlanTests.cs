using System;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Scrub;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    public class ScrubPlanTests
    {
        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

        private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);

        [Fact]
        public void APlanIsFindWithPairs_RemovedFiles_AndComments()
        {
            ScrubPlan plan = ScrubPlan.Parse(
                "# what goes\r\nfind: old name\r\nwith: a name\r\n\r\nfind: gone entirely\nwith:\nremove: local\\settings.json\n");

            Assert.Equal(2, plan.ReplacementCount);
            Assert.Equal(new[] { "local/settings.json" }, plan.RemovedPaths);
            Assert.True(plan.Removes("local/settings.json"));
            Assert.False(plan.Removes("local/other.json"));
            Assert.Equal("a name was here, and  too", Text(plan.Apply(Bytes("old name was here, and gone entirely too"))));
        }

        [Fact]
        public void EveryOccurrenceIsReplaced_AndTheRestIsUntouchedToTheByte()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: Marisol\nwith: <account>\n");
            byte[] content = Bytes("﻿line one Marisol\r\nline two\tMarisol Marisol\nΩμ end");

            byte[] result = plan.Apply(content);

            Assert.Equal("﻿line one <account>\r\nline two\t<account> <account>\nΩμ end", Text(result));
        }

        [Fact]
        public void ReplacementsRunInOrder_EachOverTheResultOfTheOneBefore()
        {
            ScrubPlan plan = ScrubPlan.Parse(
                "find: Shield Guard's wall\nwith: the product's wall\nfind: Shield Guard\nwith: the product\n");

            Assert.Equal(
                "the product's wall, and the product alone",
                Text(plan.Apply(Bytes("Shield Guard's wall, and Shield Guard alone"))));
        }

        [Fact]
        public void TextInAnotherScriptIsFoundByItsBytes()
        {
            string folder = "Ωμέγα";
            ScrubPlan plan = ScrubPlan.Parse("find: Cloud\\" + folder + "\nwith: Cloud\\Documents\n");

            Assert.Equal("in Cloud\\Documents\\x", Text(plan.Apply(Bytes("in Cloud\\" + folder + "\\x"))));
        }

        [Fact]
        public void UnchangedContentComesBackAsTheSameArray()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: absent\nwith: x\n");
            byte[] content = { 0, 1, 2, 255, 13, 10 };

            Assert.Same(content, plan.Apply(content));
        }

        [Fact]
        public void BinaryContentIsOnlyChangedWhereItMatches()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: AB\nwith: xyz\n");
            byte[] content = { 0, 200, (byte)'A', (byte)'B', 0, 255 };

            Assert.Equal(new byte[] { 0, 200, (byte)'x', (byte)'y', (byte)'z', 0, 255 }, plan.Apply(content));
        }

        [Fact]
        public void A_plan_names_the_files_of_checksums()
        {
            ScrubPlan plan = ScrubPlan.Parse("sums: docs\\old\\SHA256SUMS.txt\n");

            Assert.Equal(new[] { "docs/old/SHA256SUMS.txt" }, plan.ChecksumFiles);
            Assert.True(plan.HoldsChecksums("docs/old/SHA256SUMS.txt"));
            Assert.False(plan.HoldsChecksums("SHA256SUMS.txt"));
        }

        [Fact]
        public void The_name_and_the_address_of_a_signature_go_through_the_plan_and_its_time_does_not()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: marisol\nwith: someone\nfind: 17\nwith: 0\nfind: author\nwith: x\nfind: commit\nwith: y\n");

            Assert.Equal(
                "author the x someone <0+someone@example.com> 1700000017 +0117",
                plan.ApplyToHead("author the author marisol <17+marisol@example.com> 1700000017 +0117"));
            Assert.Equal("committer someone <> 17 +0000", plan.ApplyToHead("committer marisol <> 17 +0000"));
            Assert.Equal("tagger someone <> 17 +0000", plan.ApplyToHead("tagger marisol <> 17 +0000"));
        }

        [Theory]
        [InlineData("tree 1717")]
        [InlineData("encoding marisol")]
        [InlineData("author marisol without an address")]
        [InlineData("authored marisol <> 17 +0000")]
        public void Any_other_line_of_a_head_stays(string line)
        {
            Assert.Equal(line, ScrubPlan.Parse("find: marisol\nwith: someone\nfind: 17\nwith: 0\n").ApplyToHead(line));
        }

        /// <summary>The plan's rule in its plainest form: each pair over all of the text, one after the other.</summary>
        private static string PairByPair(string text, (string Find, string With)[] pairs)
        {
            foreach ((string find, string with) in pairs)
            {
                text = text.Replace(find, with);
            }

            return text;
        }

        [Fact]
        public void Only_the_lines_with_a_find_are_looked_at_and_nothing_comes_out_otherwise()
        {
            var random = new Random(172);
            string Word(int longest, string letters) => new string(Enumerable.Range(0, random.Next(1, longest + 1)).Select(_ => letters[random.Next(letters.Length)]).ToArray());
            int changed = 0;
            for (int round = 0; round < 3000; round++)
            {
                // Three letters, so that a pair's text makes the find of a later pair again and again.
                (string Find, string With)[] pairs = Enumerable.Range(0, random.Next(1, 5)).Select(_ => (Word(3, "abc"), random.Next(4) == 0 ? "" : Word(3, "abc"))).ToArray();
                string text = Word(30, "aabbccc\n\r. ");
                ScrubPlan plan = ScrubPlan.Parse(string.Concat(pairs.Select(p => "find: " + p.Find + "\nwith: " + p.With + "\n")));

                string result = Text(plan.Apply(Bytes(text)));

                Assert.Equal(PairByPair(text, pairs), result);
                changed += result == text ? 0 : 1;
            }

            Assert.InRange(changed, 1000, 2999);
        }

        [Theory]
        [InlineData("with: x\n", "needs a find")]
        [InlineData("find: a\nfind: b\nwith: c\n", "has no with")]
        [InlineData("find: a\n", "last find has no with")]
        [InlineData("find: \nwith: x\n", "empty find")]
        [InlineData("replace a with b\n", "is not a find")]
        public void APlanThatCannotBeReadIsRefused(string text, string reason)
        {
            FormatException problem = Assert.Throws<FormatException>(() => ScrubPlan.Parse(text));

            Assert.Contains(reason, problem.Message);
        }

        [Fact]
        public void The_first_text_that_is_left_is_told_by_its_place_and_its_number()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: one\nwith: 1\nfind: two\nwith: 2\nfind: tw\nwith: 3\n");

            Assert.Equal(3, plan.FirstFind(Bytes("to two one"), 0, out int number));
            Assert.Equal(2, number);
            Assert.Equal(7, plan.FirstFind(Bytes("to two one"), 5, out number));
            Assert.Equal(1, number);
            Assert.Equal(-1, plan.FirstFind(Bytes("to t on"), 0, out number));
            Assert.Equal(0, number);
        }
    }
}
