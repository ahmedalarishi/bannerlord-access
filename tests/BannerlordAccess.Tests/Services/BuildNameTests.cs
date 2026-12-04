using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The log names the build it was written by (round 115): its version, the commit it was
    /// built from, and when its library was written. A report from the game is held against
    /// the build it was made with, and a deploy in the middle of a round carries changes no
    /// commit has yet: the time tells those apart.
    /// </summary>
    public class BuildNameTests
    {
        private static readonly DateTime Written = new DateTime(2026, 12, 4, 5, 46, 13);

        [Fact]
        public void A_build_is_named_by_its_version_its_commit_and_when_it_was_written()
        {
            Assert.Equal(
                "0.1.0, commit 32f1881, built 2026-12-04 05:46",
                BuildName.Of("0.1.0+32f188130ba871f54d55876959204f71492e9334", Written));
        }

        [Fact]
        public void A_build_made_outside_a_repository_has_no_commit_to_name()
        {
            Assert.Equal("0.1.0, built 2026-12-04 05:46", BuildName.Of("0.1.0", Written));
        }

        [Fact]
        public void A_short_commit_is_named_as_it_is()
        {
            Assert.Equal("0.1.0, commit abc", BuildName.Of("0.1.0+abc", null));
        }

        [Fact]
        public void Without_a_version_or_a_time_the_line_still_says_so()
        {
            Assert.Equal("an unnamed build", BuildName.Of(null, null));
            Assert.Equal("an unnamed build, built 2026-12-04 05:46", BuildName.Of("  ", Written));
        }
    }
}
