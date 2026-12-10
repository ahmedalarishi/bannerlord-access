using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The unattended tour's look at the screen on top (round 131): the screen the Down arrow
    /// would address, its rows as the list shows them, and the cursor's place, read live. A
    /// look speaks nothing and changes nothing, not even the introduction of a screen that
    /// attached in silence beneath another.
    /// </summary>
    public class NarrationCoordinatorProbeTests
    {
        private sealed class FakeRow
        {
            public FakeRow(string name, bool hidden = false)
            {
                Name = name;
                IsHidden = hidden;
            }

            public string Name { get; }

            public bool IsHidden { get; }

            public bool IsEnabled { get; } = true;
        }

        private sealed class FakeInventory
        {
            public List<FakeRow> Rows { get; } = new List<FakeRow>();
        }

        private sealed class FakeConversation
        {
            public List<FakeRow> AnswerList { get; } = new List<FakeRow> { new FakeRow("Hand over your goods.") };
        }

        private sealed class FakeEncounterMenu
        {
            public List<FakeRow> ItemList { get; } = new List<FakeRow> { new FakeRow("Attack!") };
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;

        public NarrationCoordinatorProbeTests()
        {
            _registry.Register(typeof(FakeInventory).FullName!, new ScreenDescriptor("Inventory")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                ItemHiddenProperty = "IsHidden",
            });
            _registry.Register(typeof(FakeConversation).FullName!, new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "AnswerList",
                ItemTextProperty = "Name",
                StackPriority = 10,
            });
            _registry.Register(typeof(FakeEncounterMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "Name",
                YieldsToHigherPriority = true,
            });
            _coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        private FakeInventory Inventory(params FakeRow[] rows)
        {
            var inventory = new FakeInventory();
            inventory.Rows.AddRange(rows);
            _coordinator.OnMovieLoaded("Inventory", inventory);
            return inventory;
        }

        [Fact]
        public void With_no_screen_there_is_nothing_to_look_at()
        {
            Assert.Null(_coordinator.ProbeTop());
        }

        [Fact]
        public void A_screen_just_opened_shows_its_rows_and_the_cursor_above_the_first()
        {
            FakeInventory inventory = Inventory(new FakeRow("Sword"), new FakeRow("Shield"), new FakeRow("Bread"));

            TopScreenProbe probe = _coordinator.ProbeTop()!;

            Assert.Equal("Inventory", probe.ScreenName);
            Assert.Same(inventory, probe.Identity);
            Assert.Equal(3, probe.RowCount);
            Assert.Equal(-1, probe.Position);
            Assert.Null(probe.RowText);
        }

        [Fact]
        public void The_look_follows_the_down_arrow_to_the_last_row()
        {
            Inventory(new FakeRow("Sword"), new FakeRow("Shield"), new FakeRow("Bread"));

            _coordinator.MoveNext();
            Assert.Equal(0, _coordinator.ProbeTop()!.Position);
            Assert.Equal("Sword", _coordinator.ProbeTop()!.RowText);

            _coordinator.MoveNext();
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            TopScreenProbe probe = _coordinator.ProbeTop()!;
            Assert.Equal(2, probe.Position);
            Assert.Equal("Bread", probe.RowText);
        }

        [Fact]
        public void Hidden_rows_are_neither_counted_nor_a_place_of_the_cursor()
        {
            Inventory(new FakeRow("Sword"), new FakeRow("Hidden", hidden: true), new FakeRow("Bread"));

            _coordinator.MoveNext();
            _coordinator.MoveNext();
            TopScreenProbe probe = _coordinator.ProbeTop()!;

            Assert.Equal(2, probe.RowCount);
            Assert.Equal(1, probe.Position);
            Assert.Equal("Bread", probe.RowText);
        }

        [Fact]
        public void A_look_speaks_nothing()
        {
            Inventory(new FakeRow("Sword"), new FakeRow("Shield"));
            _coordinator.MoveNext();
            int spoken = _reader.Announced.Count;

            _coordinator.ProbeTop();
            _coordinator.ProbeTop();

            Assert.Equal(spoken, _reader.Announced.Count);
        }

        /// <summary>
        /// A screen that attached beneath a conversation is introduced by the first gesture
        /// after the conversation's layer stops taking input. A look is no gesture.
        /// </summary>
        [Fact]
        public void A_look_does_not_introduce_a_screen_that_attached_in_silence()
        {
            bool conversationLive = true;
            _coordinator.OnMovieLoaded("MapConversation", new FakeConversation(), () => conversationLive);
            _coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());
            conversationLive = false;
            int spoken = _reader.Announced.Count;

            TopScreenProbe probe = _coordinator.ProbeTop()!;

            Assert.Equal("Menu", probe.ScreenName);
            Assert.Equal(spoken, _reader.Announced.Count);

            _coordinator.MoveNext();
            Assert.True(_reader.Announced.Count > spoken + 1, "The gesture after the look did not introduce the menu.");
        }
    }
}
