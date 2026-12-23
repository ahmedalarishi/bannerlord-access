using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What came of a press that the game answered with a question of its own (round 122).
    /// Smelting a weapon locked in the inventory brings a Yes or No dialog, and the weapon is
    /// smelted inside that dialog's answer, where no row of the smithy is there to speak. So
    /// the list is asked once its screen is in front again.
    /// </summary>
    public class NarrationCoordinatorWhatHappenedTests
    {
        private sealed class FakeSmithy
        {
        }

        private sealed class FakeQuestion
        {
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeQuestion _question = new FakeQuestion();
        private string? _outcome;
        private bool _available = true;

        private NarrationCoordinator Open()
        {
            _registry.Register(typeof(FakeSmithy).FullName!, new ScreenDescriptor("Smithy")
            {
                CustomListSource = (_, __) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Smelt",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { },
                    whatHappened: () =>
                    {
                        string? outcome = _outcome;
                        _outcome = null;
                        return outcome;
                    }),
            });
            _registry.Register(typeof(FakeQuestion).FullName!, new ScreenDescriptor("Question"));
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Crafting", new FakeSmithy(), () => _available);
            coordinator.Tick();
            return coordinator;
        }

        [Fact]
        public void TheOutcomeWaitsForItsScreen_AndIsSaidOnceBehindTheRest()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.OnMovieLoaded("SingleQuery", _question);
            _outcome = "Smelted, 1 left.";
            coordinator.Tick();
            Assert.DoesNotContain(_screenReader.Announced, said => said.Text == "Smelted, 1 left.");

            coordinator.OnMovieReleased(_question);
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(("Smelted, 1 left.", AnnouncementPriority.High), _screenReader.Announced.Last());
            Assert.Single(_screenReader.Announced, said => said.Text == "Smelted, 1 left.");
        }

        /// <summary>
        /// Round 163: a row that turned the list into another asks first, and the answer comes later.
        /// The list is the first one again by then, and the cursor stands where the source says, as
        /// after a press that needed no question: on the row that was opened, which is read.
        /// </summary>
        [Theory]
        [InlineData("", "Tower's place: Empty, 2 of 2")]
        [InlineData("Thrown away.", "Thrown away. Tower's place: Empty, 2 of 2")]
        public void OnAListThatAKeyTurnsIntoAnother_TheCursorGoesWhereItBelongs_AndTheRowIsRead(string outcome, string said)
        {
            bool theChoiceIsOpen = true;
            string[] Rows() => theChoiceIsOpen ? new[] { "Cancel" } : new[] { "Ram's place: Empty", "Tower's place: Empty" };
            NarrationCoordinator coordinator = OpenWith(rebuilds: true, Rows, focusIndexAfterRebuild: _ => 1);
            coordinator.MoveNext();
            Assert.Equal("Cancel, 1 of 1", _screenReader.Announced.Last().Text);

            theChoiceIsOpen = false;
            _outcome = outcome;
            int before = _screenReader.Announced.Count;
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal((said, AnnouncementPriority.High), Assert.Single(_screenReader.Announced.Skip(before)));
            coordinator.MovePrevious();
            Assert.Equal("Ram's place: Empty, 1 of 2", _screenReader.Announced.Last().Text);
        }

        /// <summary>Every other list stays as it is: an outcome without words says nothing there, and the cursor stays.</summary>
        [Fact]
        public void OnAListThatStays_AnOutcomeWithoutWordsIsNothing()
        {
            NarrationCoordinator coordinator = OpenWith(rebuilds: false, () => new[] { "First", "Second" }, focusIndexAfterRebuild: _ => 1);
            coordinator.MoveNext();
            int before = _screenReader.Announced.Count;

            _outcome = string.Empty;
            coordinator.Tick();
            Assert.Equal(before, _screenReader.Announced.Count);
            coordinator.ReadCurrent();
            Assert.Equal("First, 1 of 2", _screenReader.Announced.Last().Text);
        }

        /// <summary>The smithy with other rows, whose list a key can turn into another where it <paramref name="rebuilds"/>.</summary>
        private NarrationCoordinator OpenWith(bool rebuilds, System.Func<string[]> rows, System.Func<int, int> focusIndexAfterRebuild)
        {
            NarrationCoordinator coordinator = Open();
            ScreenDescriptor screen = _registry.Resolve(typeof(FakeSmithy))!;
            screen.ActivateRebuildsList = rebuilds;
            screen.CustomListSource = (_, __) => new ListSource(
                count: () => rows().Length,
                textAt: row => rows()[row],
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                focusIndexAfterRebuild: focusIndexAfterRebuild,
                whatHappened: () =>
                {
                    string? outcome = _outcome;
                    _outcome = null;
                    return outcome;
                });
            coordinator.OnMovieLoaded("Crafting", new FakeSmithy(), () => _available);
            coordinator.Tick();
            return coordinator;
        }

        [Fact]
        public void ACoveredScreenIsNotAsked()
        {
            NarrationCoordinator coordinator = Open();
            _available = false;
            _outcome = "Smelted, 1 left.";

            coordinator.Tick();

            Assert.Equal("Smelted, 1 left.", _outcome);
        }
    }
}
