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
    /// priority: a lower-priority context loading later slots BENEATH any live
    /// higher-priority one, so conversations keep the keys until they end.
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
            Assert.Equal("Hand over your goods., 1 of 1", _reader.Announced.Last().Text);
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

            Assert.Equal("Attack!, 1 of 1", _reader.Announced.Last().Text);
        }

        [Fact]
        public void EqualPriorities_KeepPlainAttachOrder()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());
            coordinator.OnMovieLoaded("MapConversation", new FakeConversation());

            coordinator.MoveNext();

            Assert.Equal("Hand over your goods., 1 of 1", _reader.Announced.Last().Text);
        }
    }
}
