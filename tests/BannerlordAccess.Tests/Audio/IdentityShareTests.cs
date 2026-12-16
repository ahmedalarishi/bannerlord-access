using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The number that is worked out from a thing's identity alone (round 144 for the
    /// start of a beat; round 146 a second one, for a person's own pace). It has to be the
    /// same on every machine, far apart for neighbours, and the second number of a thing
    /// must have nothing to do with its first.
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

        [Theory]
        [InlineData("agent:0", 0.8528995998203754)]
        [InlineData("agent:1", 0.6574581798631698)]
        [InlineData("agent:2", 0.3474215539172292)]
        [InlineData("agent:12", 0.027237003203481436)]
        [InlineData("agent:13", 0.9127317687962204)]
        [InlineData("chair:7", 0.49045724933966994)]
        [InlineData("", 0.09411429055035114)]
        public void A_share_for_a_purpose_is_another_number_the_same_on_every_machine(string id, double share)
        {
            // The purpose's word is hashed after the identity. Worked out apart from the
            // mod's code, in another language.
            Assert.Equal(share, IdentityShare.Of(id, "pace"), 12);
        }

        [Fact]
        public void With_no_purpose_named_it_is_the_plain_share()
        {
            Assert.Equal(IdentityShare.Of("agent:12"), IdentityShare.Of("agent:12", null));
            Assert.Equal(IdentityShare.Of("agent:12"), IdentityShare.Of("agent:12", string.Empty));
        }

        [Fact]
        public void An_identity_that_is_missing_counts_as_an_empty_one()
        {
            Assert.Equal(IdentityShare.Of(string.Empty), IdentityShare.Of(null!));
            Assert.Equal(IdentityShare.Of(string.Empty, "pace"), IdentityShare.Of(null!, "pace"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("pace")]
        public void Neighbours_get_numbers_far_apart(string? purpose)
        {
            // People who came into a scene together have numbers in a row. A share made
            // from the number itself would have a whole group begin together.
            double[] shares = Enumerable.Range(0, 200).Select(index => IdentityShare.Of("agent:" + index, purpose)).ToArray();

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

        [Theory]
        [InlineData(null)]
        [InlineData("pace")]
        public void A_share_is_more_than_nothing_and_at_the_most_one(string? purpose)
        {
            foreach (int index in Enumerable.Range(0, 1000))
            {
                double share = IdentityShare.Of("agent:" + index, purpose);
                Assert.True(share > 0 && share <= 1, $"agent:{index} has {share}");
            }
        }

        [Fact]
        public void The_number_for_a_purpose_has_nothing_to_do_with_the_plain_one()
        {
            // Among a thousand people, those whose plain numbers lie within a fiftieth of
            // each other: their numbers for a purpose lie as far apart as any two do, a
            // third on average. Counted apart from the mod's code: 19812 such pairs, 0.336
            // apart. Were the second number the first one again, it would be 0.021.
            double[] plain = Enumerable.Range(0, 1000).Select(index => IdentityShare.Of("agent:" + index)).ToArray();
            double[] other = Enumerable.Range(0, 1000).Select(index => IdentityShare.Of("agent:" + index, "pace")).ToArray();

            int pairs = 0;
            double apart = 0;
            for (int one = 0; one < plain.Length; one++)
            {
                for (int two = one + 1; two < plain.Length; two++)
                {
                    double distance = Math.Abs(plain[one] - plain[two]);
                    if (Math.Min(distance, 1 - distance) < 0.02)
                    {
                        pairs++;
                        apart += Math.Abs(other[one] - other[two]);
                    }
                }
            }

            Assert.Equal(19812, pairs);
            Assert.InRange(apart / pairs, 0.3, 0.37);
        }
    }
}
