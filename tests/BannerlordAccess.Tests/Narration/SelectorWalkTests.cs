using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The walk through a selector's choices where the game does not answer what the walk
    /// asks (round 129). The stops on closed choices are held where a player meets them, on
    /// the campaign start screen: StartingOptionsSourceTests.
    /// </summary>
    public class SelectorWalkTests : ScreenBuilderTests
    {
        // A choice as a game update could leave it: it no longer says whether it can be
        // chosen. It is no fake of today's game type, so it is not held to one.
        private sealed class ChoiceThatDoesNotSay
        {
            public ChoiceThatDoesNotSay(string text)
            {
                StringItem = text;
            }

            public string StringItem { get; }
        }

        private sealed class SelectorOfSuchChoices
        {
            public List<ChoiceThatDoesNotSay> ItemList { get; } = new List<ChoiceThatDoesNotSay>
            {
                new ChoiceThatDoesNotSay("Low"),
                new ChoiceThatDoesNotSay("Medium"),
                new ChoiceThatDoesNotSay("High"),
            };

            public int SelectedIndex { get; set; }

            public void ExecuteSelectNextItem() => SelectedIndex = (SelectedIndex + 1) % ItemList.Count;

            public void ExecuteSelectPreviousItem() => SelectedIndex = SelectedIndex <= 0 ? ItemList.Count - 1 : SelectedIndex - 1;
        }

        private SelectorWalk Walk() => new SelectorWalk(Log);

        /// <summary>
        /// Closed is what the game calls closed. A choice that does not say is not called
        /// disabled: the game's own arrow steps as it always did, and the log names what
        /// was missing, once.
        /// </summary>
        [Fact]
        public void AChoiceThatDoesNotSayWhetherItCanBeChosen_IsLeftToTheGameOwnArrow()
        {
            var selector = new SelectorOfSuchChoices();
            SelectorWalk walk = Walk();

            Assert.Null(walk.Step(selector, 1));
            Assert.Equal(1, selector.SelectedIndex);
            Assert.Null(walk.Step(selector, 1));
            Assert.Equal(2, selector.SelectedIndex);
            Assert.Null(walk.Step(selector, -1));
            Assert.Equal(1, selector.SelectedIndex);

            string warning = Assert.Single(TakeWarnings());
            Assert.Contains("CanBeSelected", warning);
        }

        /// <summary>No selector, or one without choices: nothing is said, and the game's arrow is not asked.</summary>
        [Fact]
        public void WithoutASelector_OrWithoutChoices_NothingIsSaid_AndNothingIsAskedOfTheGame()
        {
            SelectorWalk walk = Walk();
            var empty = new FakeSelector { SelectedIndex = -1 };

            Assert.Null(walk.Step(null, 1));
            Assert.Null(walk.Step(empty, 1));
            Assert.Null(walk.Step(empty, -1));

            Assert.Equal(-1, empty.SelectedIndex);
        }

        /// <summary>
        /// A selector with nothing chosen yet, which the game marks with minus one: Right
        /// goes to the first choice and Left to the last, as the game's arrows do.
        /// </summary>
        [Fact]
        public void WithNothingChosenYet_RightGoesToTheFirstChoice_AndLeftToTheLast()
        {
            var first = new FakeSelector(-1, "Low", "Medium", "High");
            var last = new FakeSelector(-1, "Low", "Medium", "High");

            Assert.Null(Walk().Step(first, 1));
            Assert.Null(Walk().Step(last, -1));

            Assert.Equal(0, first.SelectedIndex);
            Assert.Equal(2, last.SelectedIndex);
        }
    }
}
