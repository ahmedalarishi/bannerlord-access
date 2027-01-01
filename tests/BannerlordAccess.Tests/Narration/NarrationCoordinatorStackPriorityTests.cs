using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Map encounters stack a conversation FIRST and the encounter menu OVER it, while
    /// the conversation stays the game's interactive surface (field round: arrows went
    /// to the menu, the looter's answers were unreachable). Descriptors carry a stack
    /// priority, and a screen that yields to it (the game menu) slots BENEATH any live
    /// higher-priority one, so conversations keep the keys until they end. Round 92,
    /// from the field log: the pause menu opened over a conversation was slotted
    /// beneath it too and never spoke — every other screen now takes the top.
    /// </summary>
    public class NarrationCoordinatorStackPriorityTests
    {
        private sealed class FakeAnswer
        {
            public FakeAnswer(string text)
            {
                ItemText = text;
            }

            public string ItemText { get; }

            public bool IsEnabled { get; } = true;
        }

        private sealed class FakeConversation
        {
            public List<FakeAnswer> AnswerList { get; } = new List<FakeAnswer>
            {
                new FakeAnswer("Hand over your goods."),
            };
        }

        private sealed class FakeEncounterMenu
        {
            public List<FakeAnswer> ItemList { get; } = new List<FakeAnswer> { new FakeAnswer("Attack!") };
        }

        private sealed class FakePauseMenu
        {
            public List<FakeAnswer> MenuItems { get; } = new List<FakeAnswer> { new FakeAnswer("Return to the game") };
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeConversation).FullName!, new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "AnswerList",
                ItemTextProperty = "ItemText",
                StackPriority = 10,
            });
            _registry.Register(typeof(FakeEncounterMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
                YieldsToHigherPriority = true,
            });
            _registry.Register(typeof(FakePauseMenu).FullName!, new ScreenDescriptor("Pause menu")
            {
                ListPropertyName = "MenuItems",
                ItemTextProperty = "ItemText",
            });
            return new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void AMenuLoadingOverAConversation_SlotsBeneathIt()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("MapConversation", new FakeConversation());
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());

            coordinator.MoveNext();

            // The conversation keeps the keys: browsing reads its answers, not the menu.
            Assert.Equal("Hand over your goods. 1 of 1", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TheConversationEnding_HandsTheKeysToTheMenu()
        {
            var coordinator = CreateCoordinator();
            var conversation = new FakeConversation();
            coordinator.OnMovieLoaded("MapConversation", conversation);
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());

            coordinator.OnMovieReleased(conversation);
            coordinator.MoveNext();

            Assert.Equal("Attack! 1 of 1", _reader.Announced.Last().Text);
        }

        [Fact]
        public void AConversationLoadingOverAMenu_TakesTheTop()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());
            coordinator.OnMovieLoaded("MapConversation", new FakeConversation());

            coordinator.MoveNext();

            Assert.Equal("Hand over your goods. 1 of 1", _reader.Announced.Last().Text);
        }

        /// <summary>The menu yields to a higher priority only. Over a screen of its own it takes the top, as every screen does.</summary>
        [Fact]
        public void EqualPriorities_KeepPlainAttachOrder()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu());
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());

            coordinator.MoveNext();

            Assert.Equal("Attack! 1 of 1", _reader.Announced.Last().Text);
        }

        // Round 61: the weaponsmith's trade screen loading over a scene conversation.
        // The trade screen COVERS the conversation (its layer deactivates), so the
        // newcomer belongs on top — beneath-slotting is only for surfaces that are
        // still interactive (the map-encounter case above).
        [Fact]
        public void AScreenLoadingWhileTheConversationIsSuspended_TakesTheTop()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded(
                "SPConversation", new FakeConversation(), isNavigationAvailable: () => false);
            coordinator.OnMovieLoaded("Inventory", new FakeEncounterMenu());

            coordinator.MoveNext();

            Assert.Equal("Attack! 1 of 1", _reader.Announced.Last().Text);
        }

        [Fact]
        public void InputFallsThroughASuspendedConversation_ToTheScreenBeneath()
        {
            bool conversationLive = true;
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded(
                "SPConversation", new FakeConversation(), isNavigationAvailable: () => conversationLive);
            coordinator.OnMovieLoaded("Inventory", new FakeEncounterMenu()); // slots beneath

            conversationLive = false; // the trade screen covers the conversation
            coordinator.MoveNext();

            // The screen attached silently beneath; falling through introduces it
            // once, then the gesture reads the row.
            Assert.Equal("Attack! 1 of 1", _reader.Announced.Last().Text);
            Assert.Contains(_reader.Announced, a => a.Text.StartsWith("Menu"));

            coordinator.MoveNext();
            Assert.Equal(1, _reader.Announced.Count(a => a.Text.StartsWith("Menu")));
        }

        [Fact]
        public void ABeneathSlottedScreen_AttachesSilently()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("MapConversation", new FakeConversation());
            int announcedBefore = _reader.Announced.Count;

            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());

            // Announcing a surface that does not own the keys spoke over the live
            // conversation (round 61) — beneath-slotted attaches stay quiet.
            Assert.Equal(announcedBefore, _reader.Announced.Count);
        }

        // Round 92, the field log: Escape in a tavern conversation opened the game's
        // pause menu, which was filed beneath the conversation and never spoke; the
        // arrows kept browsing the answers under it.
        [Fact]
        public void APauseMenuOpeningOverAConversation_TakesTheTopAndIntroducesItself()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", new FakeConversation());

            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu());
            Assert.StartsWith("Pause menu", _reader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Return to the game, 1 of 1", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ClosingThePauseMenu_HandsTheKeysBackToTheConversation()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", new FakeConversation());
            var pauseMenu = new FakePauseMenu();
            coordinator.OnMovieLoaded("EscapeMenu", pauseMenu);

            coordinator.OnMovieReleased(pauseMenu);
            coordinator.MoveNext();

            Assert.Equal("Hand over your goods. 1 of 1", _reader.Announced.Last().Text);
        }
    }
}
