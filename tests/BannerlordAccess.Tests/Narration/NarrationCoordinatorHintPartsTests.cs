using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A hint in parts (round 155, the owner's word for the game's menus): the game changes the
    /// screen in place, and what follows the new text is only what the player did not hear of
    /// the keys the last time.
    /// </summary>
    public class NarrationCoordinatorHintPartsTests
    {
        private sealed class FakeScreen
        {
            public string Text { get; set; } = string.Empty;
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeScreen _screen = new FakeScreen { Text = "A town." };
        private readonly NarrationCoordinator _coordinator;
        private IReadOnlyList<string> _keys = new[] { "Up and down browse.", "Tab chooses Leave." };

        public NarrationCoordinatorHintPartsTests()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Menu")
            {
                AnnounceProperties = new[] { "Text" },
                ReannounceOnPropertyChange = new[] { "Text" },
                ScreenNameSpeech = ScreenNameSpeech.Never,
                AttachHintParts = (viewModel, log) => _keys,
            });
            _coordinator = new NarrationCoordinator(_screenReader, registry, new LogService(new FakeLogSink()));
            _coordinator.OnMovieLoaded("Menu", _screen);
        }

        private IReadOnlyList<string> SaidAfter(string text, params string[] keys)
        {
            _screenReader.Announced.Clear();
            _screen.Text = text;
            _keys = keys;
            _coordinator.OnViewModelPropertyChanged(_screen, "Text");
            return _screenReader.Announced.ConvertAll(said => said.Text);
        }

        [Fact]
        public void The_opening_says_every_part()
        {
            Assert.Equal(new[] { "A town. Up and down browse. Tab chooses Leave." }, _screenReader.Announced.ConvertAll(said => said.Text));
        }

        [Fact]
        public void A_change_says_its_text_and_the_parts_that_are_new()
        {
            Assert.Equal(
                new[] { "The keep. Tab chooses Back to town center." },
                SaidAfter("The keep.", "Up and down browse.", "Tab chooses Back to town center."));
        }

        [Fact]
        public void A_change_with_the_same_keys_says_its_text_alone()
        {
            Assert.Equal(new[] { "The town, a day later." }, SaidAfter("The town, a day later.", "Up and down browse.", "Tab chooses Leave."));
        }

        /// <summary>What counts is the last time, and not whether it was ever heard: the way back out changes the key again.</summary>
        [Fact]
        public void A_part_that_was_gone_is_new_when_it_comes_back()
        {
            SaidAfter("The keep.", "Up and down browse.", "Tab chooses Back to town center.");

            Assert.Equal(new[] { "A town. Tab chooses Leave." }, SaidAfter("A town.", "Up and down browse.", "Tab chooses Leave."));
        }

        [Fact]
        public void A_part_that_is_gone_is_not_spoken_of()
        {
            Assert.Equal(new[] { "Bandits." }, SaidAfter("Bandits.", "Up and down browse."));
        }

        /// <summary>
        /// The game empties a text before it sets the next, or leaves a lone sign in it. The keys
        /// are not said into that, and they still count as new when the text is there.
        /// </summary>
        [Fact]
        public void While_the_text_says_nothing_the_keys_wait_for_it()
        {
            Assert.Empty(SaidAfter(".", "Tab chooses Back to town center."));

            Assert.Equal(
                new[] { "The keep. Tab chooses Back to town center." },
                SaidAfter("The keep.", "Tab chooses Back to town center."));
        }
    }
}
