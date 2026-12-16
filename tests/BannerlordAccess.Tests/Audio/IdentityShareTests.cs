using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The number that is worked out from a thing's identity alone (round 144): the share
    /// of its first period after which its beat starts. It has to be the same on every
    /// machine, and far apart for neighbours.
    /// </summary>
    public class IdentityShareTests
    {
        [Theory]
        [InlineData("agent:0", 0.941237214487046)]
        [InlineData("agent:1", 0.7033295687288046)]
        [InlineData("agent:2", 0.6166874966584146)]
        [InlineData("agent:12", 0.8630181162152439)]
        [InlineData("agent:13", 0.9717521632555872)]
        [InlineData("chair:7", 0.9527155633550137)]
        [InlineData("", 0.6689221886917949)]
        public void The_share_is_worked_out_from_the_identity_the_same_on_every_machine(string id, double share)
        {
            // The numbers were worked out apart from the mod's code, in another language.
            Assert.Equal(share, IdentityShare.Of(id), 12);
        }

        [Fact]
        public void An_identity_that_is_missing_counts_as_an_empty_one()
        {
            Assert.Equal(IdentityShare.Of(string.Empty), IdentityShare.Of(null!));
        }

        [Fact]
        public void Neighbours_get_numbers_far_apart()
        {
            // People who came into a scene together have numbers in a row. A share made
            // from the number itself would have a whole group begin together.
            double[] shares = Enumerable.Range(0, 200).Select(index => IdentityShare.Of("agent:" + index)).ToArray();

            double apart = Enumerable.Range(0, 199)
                .Select(index => Math.Abs(shares[index] - shares[index + 1]))
                .Select(distance => Math.Min(distance, 1 - distance))
                .Average();
            Assert.True(apart >= 0.2, $"neighbours lie {apart:F3} apart on average; a quarter is what chance gives");

            int[] tenths = new int[10];
            foreach (double share in shares)
            {
                tenths[Math.Min(9, (int)(share * 10))]++;
            }

            Assert.All(tenths, count => Assert.InRange(count, 10, 35));
        }

        [Fact]
        public void A_share_is_more_than_nothing_and_at_the_most_one()
        {
            foreach (int index in Enumerable.Range(0, 1000))
            {
                double share = IdentityShare.Of("agent:" + index);
                Assert.True(share > 0 && share <= 1, $"agent:{index} has {share}");
            }
        }
    }
}
