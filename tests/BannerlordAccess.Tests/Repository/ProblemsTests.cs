using System;
using Xunit;
using Xunit.Sdk;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Every guard over the repository ends in <see cref="Problems.AssertNone"/>. If that
    /// one call could not fail, no guard could: so it is held to both of its answers.
    /// </summary>
    public class ProblemsTests
    {
        [Fact]
        public void No_problems_pass()
        {
            Problems.AssertNone(new string?[0]);
            Problems.AssertNone(new string?[] { null, null });
        }

        [Fact]
        public void One_problem_fails_and_the_failure_shows_every_problem_on_its_own_line()
        {
            var failure = Assert.ThrowsAny<XunitException>(() => Problems.AssertNone(new[] { "first thing", null, "second thing" }));

            Assert.Contains("first thing" + Environment.NewLine + "second thing", failure.Message);
        }
    }
}
