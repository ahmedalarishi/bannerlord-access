using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A line that comes by itself while a key is held (round 149, from a game: the trainer's
    /// next objective came in the instant of the parry, with the parry's key still down, and the
    /// screen reader cut it off at the key's next repeat). It is said again when the key is up.
    /// </summary>
    public class NarrationCoordinatorHeldKeyTests
    {
        private const float PastTheFirstRepeat = 0.3f;

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;
        private readonly FakeNoticeViewModel _objective = new FakeNoticeViewModel { NoticeContentText = "Go to trainer." };

        public NarrationCoordinatorHeldKeyTests()
        {
            _coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, Objective());
            _coordinator.OnMovieLoaded("objectives", _objective);
            _coordinator.SayAgainWhatAKeyCutOff(null);
            _screenReader.Announced.Clear();
        }

        private static ScreenDescriptor Objective() => new ScreenDescriptor("Objective")
        {
            IsOverlay = true,
            ReannounceOnPropertyChange = new[] { "NoticeContentText" },
            OverlayQuietOnRepeat = true,
            OverlayComposer = (viewModel, log) => Text(viewModel, "Objective. "),
            OverlayReview = (viewModel, log) => Text(viewModel, "Read by its key. Objective. "),
        };

        private static string? Text(object viewModel, string before)
        {
            string text = ((FakeNoticeViewModel)viewModel).NoticeContentText;
            return text.Length == 0 ? null : before + text;
        }

        private List<string> Said => _screenReader.Announced.Select(line => line.Text).ToList();

        private void TheObjectiveBecomes(string text)
        {
            _objective.NoticeContentText = text;
            _coordinator.OnViewModelPropertyChanged(_objective, "NoticeContentText");
        }

        private void Frames(params float?[] heldFor)
        {
            foreach (float? held in heldFor)
            {
                _coordinator.SayAgainWhatAKeyCutOff(held);
            }
        }

        [Fact]
        public void It_is_said_again_once_when_the_key_is_up()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(2f, 2.1f, 2.2f);
            Assert.Equal(new[] { "Objective. Defend from left." }, Said);

            Frames(null, null);
            Assert.Equal(new[] { "Objective. Defend from left.", "Objective. Defend from left." }, Said);

            // A key that is held later is none of its business.
            Frames(0f, PastTheFirstRepeat, null);
            Assert.Equal(2, Said.Count);
        }

        [Fact]
        public void It_waits_its_turn_and_is_said_although_the_same_words_were_just_spoken()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(PastTheFirstRepeat, null);

            Assert.Equal(AnnouncementPriority.Again, _screenReader.Announced.Last().Priority);
        }

        [Fact]
        public void A_key_that_was_only_tapped_has_cut_off_nothing()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(0f, 0.1f, 0.2f, null);

            Assert.Single(Said);
        }

        [Fact]
        public void The_repeats_may_begin_after_the_line()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(0.1f, 0.2f, PastTheFirstRepeat, null);

            Assert.Equal(2, Said.Count);
        }

        [Fact]
        public void Another_key_that_is_held_on_keeps_it_waiting()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(1f, 0f, 0.1f);
            Assert.Single(Said);

            // Short as that key was, the first one had cut the line off.
            Frames(new float?[] { null });
            Assert.Equal(2, Said.Count);
        }

        [Fact]
        public void A_line_that_came_while_no_key_was_held_was_heard()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(null, 0f, PastTheFirstRepeat, null);

            Assert.Single(Said);
        }

        [Fact]
        public void What_is_said_again_is_what_stands_there_by_then()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(1f);
            _objective.NoticeContentText = "Defend from right.";
            Frames(new float?[] { null });

            Assert.Equal("Objective. Defend from right.", Said.Last());
        }

        [Fact]
        public void Nothing_is_said_again_once_the_game_has_taken_it_away()
        {
            TheObjectiveBecomes("Defend from left.");
            Frames(1f);
            _objective.NoticeContentText = string.Empty;
            Frames(new float?[] { null });
            Assert.Single(Said);

            TheObjectiveBecomes("Defend from up.");
            Frames(1f);
            _coordinator.OnMovieReleased(_objective);
            Frames(new float?[] { null });
            Assert.Equal(2, Said.Count);
        }

        /// <summary>The layer can go without a word to the mod, at a load for example. What it said last is then nobody's any more.</summary>
        [Fact]
        public void Nothing_is_said_again_of_an_overlay_whose_layer_is_gone()
        {
            bool isThere = true;
            _coordinator.OnMovieLoaded("objectives", new FakeNoticeViewModel { NoticeContentText = "Enter a training area." }, isAlive: () => isThere);
            Frames(1f);
            isThere = false;
            Frames(new float?[] { null });

            Assert.Equal(new[] { "Objective. Enter a training area." }, Said);
        }

        [Fact]
        public void Two_that_were_cut_off_are_one_line()
        {
            var hint = new FakeMenuViewModel();
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Hint")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "Anything" },
                OverlayComposer = (viewModel, log) => "Hint. Hold the key.",
            });
            _coordinator.OnMovieLoaded("hints", hint);
            TheObjectiveBecomes("Defend from left.");
            Frames(1f);
            _screenReader.Announced.Clear();
            Frames(new float?[] { null });

            Assert.Equal(new[] { "Objective. Defend from left. Hint. Hold the key." }, Said);
        }

        /// <summary>It says again what it said by itself, and not what the key for the objectives would read of it.</summary>
        [Fact]
        public void One_that_came_up_under_a_held_key_says_again_what_it_said_then()
        {
            _coordinator.OnMovieLoaded("objectives", new FakeNoticeViewModel { NoticeContentText = "Enter a training area." });
            Frames(1f, null);

            Assert.Equal(new[] { "Objective. Enter a training area.", "Objective. Enter a training area." }, Said);
        }
    }
}
