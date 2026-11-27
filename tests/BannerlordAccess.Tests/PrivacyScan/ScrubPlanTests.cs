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
        public void TheFindsAreListedForTheLeftoverSearch()
        {
            ScrubPlan plan = ScrubPlan.Parse("find: one\nwith: 1\nfind: two\nwith: 2\n");

            Assert.Equal(new[] { "one", "two" }, plan.Finds.Select(Text).ToArray());
        }
    }
}
