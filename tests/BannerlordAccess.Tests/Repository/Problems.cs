using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The one way the repository's guards say that nothing is wrong: a list of problems has
    /// to be empty, and when it is not, the failure shows each problem on a line of its own.
    /// </summary>
    internal static class Problems
    {
        /// <summary>Passes when no problem is given; a null in the list is "no problem here".</summary>
        public static void AssertNone(IEnumerable<string?> problems)
        {
            List<string> found = problems.Where(problem => problem != null).Select(problem => problem!).ToList();

            Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
        }
    }
}
