using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A test presses a row of a screen through the list, as the player's Space does (round
    /// 149). The list asks first whether the row is unavailable or has a reason against it; a
    /// press that goes straight to the row's own action passes both by. With a reason on the
    /// appearance screen's voice, Space would have played no sample there any more, and the
    /// voice's own test would still have heard one.
    /// </summary>
    public class PressedThroughTheListTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static bool PressesPastTheList(string text) =>
            text.Contains("." + nameof(ListSource.ActivateAt) + "(");

        [Fact]
        public void Every_test_presses_a_row_through_the_list()
        {
            List<string> tests = RepositoryTree.Files(Root, ".cs")
                .Where(file => file.StartsWith("tests/", StringComparison.Ordinal)
                    && !file.EndsWith("/" + nameof(PressedThroughTheListTests) + ".cs", StringComparison.Ordinal))
                .ToList();
            Assert.Contains("tests/BannerlordAccess.Tests/Narration/AppearanceSourceTests.cs", tests);

            List<string> pastTheList = tests.Where(file => PressesPastTheList(File.ReadAllText(RepositoryTree.FullPath(Root, file)))).ToList();
            Assert.Empty(pastTheList);
        }

        [Theory]
        [InlineData("source.ActivateAt(3);", true)]
        [InlineData("Screen(face).ActivateAt(3);", true)]
        [InlineData("new ListNavigator(source).Activate(3);", false)]
        [InlineData("activateAt: index => pressed.Add(index)", false)]
        public void A_press_past_the_list_is_found(string text, bool found)
        {
            Assert.Equal(found, PressesPastTheList(text));
        }
    }
}
