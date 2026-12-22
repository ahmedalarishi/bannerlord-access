using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// What the patches over a screen's own Enter ask (rounds 122 and 158). Only the keyboard's
    /// Enter is held back from the game, and only where the mod acts on it: on a barter's gold,
    /// where it asks for the amount, and everywhere in the smithy. The mouse on the game's own
    /// button, and a controller, run the same method and stay the game's.
    /// </summary>
    [Collection(PatchContextCollection.Name)]
    public sealed class ModsEnterTests : IDisposable
    {
        private sealed class FakeTable
        {
        }

        private sealed class FakeBox
        {
        }

        private const float Frame = 1f / 60f;

        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeTable _table = new FakeTable();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private int _asked;

        public ModsEnterTests()
        {
            var log = new LogService(_sink);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeTable).FullName!, new ScreenDescriptor("Barter")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(Rows),
                SuppressEnterActivation = true,
            });
            registry.Register(typeof(FakeBox).FullName!, new ScreenDescriptor("Dialog") { SuppressEnterActivation = true });
            _coordinator = new NarrationCoordinator(new FakeScreenReader(), registry, log);
            _coordinator.OnMovieLoaded("Barter", _table);
            _keys = KeyTables.Navigation(_coordinator, _keyboard);
            PatchContext.Open(log, _coordinator, null, null, KeyTables.ForThePatches(_keyboard));
        }

        public void Dispose() => PatchContext.Close();

        private List<PanelRow> Rows() => new List<PanelRow>
        {
            new PanelRow(() => "Denars", identity: "gold", enter: () =>
            {
                _asked++;
                _coordinator.OnMovieLoaded("TextQueryPopup", new FakeBox());
                return null;
            }),
            new PanelRow(() => "Horse", identity: "horse"),
        };

        /// <summary>A key goes down in one frame.</summary>
        private void Press(Key key)
        {
            _keyboard.Press(key);
            _keys.Tick(Frame);
        }

        /// <summary>The key comes up in the next: the game looks at it then, before the mod's own table or after it. Whether it goes on.</summary>
        private bool GoesOnAsItComesUp(bool theGameLooksFirst)
        {
            _keyboard.Press();
            if (!theGameLooksFirst)
            {
                _keys.Tick(Frame);
            }

            bool goesOn = ModsEnter.GoesOnToTheGame(_table);
            if (theGameLooksFirst)
            {
                _keys.Tick(Frame);
            }

            return goesOn;
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void On_a_row_with_an_Enter_of_its_own_the_games_is_held_back(bool theGameLooksFirst)
        {
            Press(Key.Down);
            Press(Key.Enter);

            Assert.False(GoesOnAsItComesUp(theGameLooksFirst));
            Assert.Equal(1, _asked);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void On_every_other_row_it_goes_on(bool theGameLooksFirst)
        {
            Press(Key.Down);
            Press(Key.Down);
            Press(Key.Enter);

            Assert.True(GoesOnAsItComesUp(theGameLooksFirst));
            Assert.Equal(0, _asked);
        }

        /// <summary>The Enter that closes the box is the game's there. It goes down over the table's gold, and is no offer either.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_Enter_that_closes_what_it_opened_does_not_reach_the_table(bool theGameLooksFirst)
        {
            Press(Key.Down);
            Press(Key.Enter);
            GoesOnAsItComesUp(theGameLooksFirst);

            Press(Key.Enter);

            Assert.False(GoesOnAsItComesUp(theGameLooksFirst));
            Assert.Equal(1, _asked);
        }

        [Fact]
        public void The_games_own_button_works_on_that_row_too()
        {
            Press(Key.Down);
            _keyboard.Press();

            Assert.True(ModsEnter.GoesOnToTheGame(_table));
        }

        [Fact]
        public void The_game_has_its_Enter_back_once_the_mod_is_unloaded()
        {
            Press(Key.Down);
            Press(Key.Enter);
            _keyboard.Press();
            PatchContext.Close();

            Assert.True(ModsEnter.GoesOnToTheGame(_table));
        }

        [Fact]
        public void A_fault_is_logged_and_leaves_the_game_its_Enter()
        {
            PatchContext.Open(new LogService(_sink), _coordinator, null, null, KeyTables.ForThePatches(new FakeBrokenKeyboard()));

            Assert.True(ModsEnter.GoesOnToTheGame(_table));
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}
