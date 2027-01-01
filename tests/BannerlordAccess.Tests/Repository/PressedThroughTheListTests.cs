using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A test presses a row of a screen through the list, as the player's Space does (round
    /// 149). The list asks first whether the row is unavailable or has a reason against it; a
    /// press that goes straight to the row's own action passes both by. With a reason on the
    /// appearance screen's voice, Space would have played no sample there any more, and the
    /// voice's own test would still have heard one. A row has two such actions, one of which
    /// gives back what to say, and the guard looks for both (round 178).
    /// </summary>
    public class PressedThroughTheListTests
    {
        private static readonly string Root = RepositoryTree.Root;

        private static readonly Regex PastTheList = new Regex(
            $@"\.({nameof(ListSource.ActivateAt)}|{nameof(ListSource.ActivateForResultAt)})!?(\??\.Invoke)?\(");

        /// <summary>No press: two lists as one are asked there for each answer that they hand on, this one among them.</summary>
        private const string AskedOfAJoinedList = "tests/BannerlordAccess.Tests/Narration/ListsInOneTests.cs: .ActivateForResultAt!(";

        [Fact]
        public void Every_test_presses_a_row_through_the_list()
        {
            List<string> found = RepositoryTree.Files(Root, ".cs")
                .Where(file => file.StartsWith("tests/", StringComparison.Ordinal)
                    && !file.EndsWith("/" + nameof(PressedThroughTheListTests) + ".cs", StringComparison.Ordinal))
                .SelectMany(file => PastTheList.Matches(RepositoryTree.Text(file)).Cast<Match>().Select(press => $"{file}: {press.Value}"))
                .ToList();

            Assert.True(found.Remove(AskedOfAJoinedList), "Nobody needs this exception any more, or the tests were not read: " + AskedOfAJoinedList);
            Problems.AssertNone(found.Select(press => press + " goes past the list. Press the row with new ListNavigator(source).Activate(index), as Space does."));
        }

        [Theory]
        [InlineData("source.ActivateAt(3);", true)]
        [InlineData("Screen(face).ActivateAt(3);", true)]
        [InlineData("source.ActivateForResultAt!(3);", true)]
        [InlineData("source.ActivateForResultAt(3);", true)]
        [InlineData("source.ActivateForResultAt?.Invoke(3);", true)]
        [InlineData("new ListNavigator(source).Activate(3);", false)]
        [InlineData("activateAt: index => pressed.Add(index)", false)]
        public void A_press_past_the_list_is_found(string text, bool found)
        {
            Assert.Equal(found, PastTheList.IsMatch(text));
        }
    }
}
