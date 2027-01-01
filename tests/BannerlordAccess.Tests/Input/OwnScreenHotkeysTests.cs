using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The keys that open and close a screen of the mod's own, here for the list of the map's
    /// notices (round 158): its key opens it on the open map alone, and under a menu the key
    /// table of the screens does. The options screen's are in ModOptionsScreenTests.
    /// </summary>
    public class OwnScreenHotkeysTests
    {
        /// <summary>A screen with nothing on it but a row that closes it.</summary>
        private sealed class AScreen : OwnScreen
        {
            private readonly Action<string> _did;

            public AScreen(IModalHost host, Action<string> did)
                : base(new FakeScreenReader(), new LogService(new FakeLogSink()), host, _ => did("opens"), _ => did("closes"), null, null)
            {
                _did = did;
            }

            protected override string NameInTheLog => "small screen";

            protected override string NameInARefusal => "The small screen";

            protected override string SaidAsItCloses => "Closed.";

            /// <summary>What a row of its own does that closes it.</summary>
            public void PressTheRow() => AskToClose();

            protected override void AfterItsRowClosedIt() => _did(IsOpen ? "the row's work, too early" : "the row's work");
        }

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly List<string> _did = new List<string>();
        private readonly AScreen _screen;
        private bool _onTheMap = true;

        public OwnScreenHotkeysTests()
        {
            _screen = new AScreen(_host, _did.Add);
        }

        private OwnScreenHotkeys Create(KeyBindings? bindings = null) =>
            KeyTables.MapNotices(_input, _screen, () => _onTheMap, bindings);

        /// <summary>A key goes down in one frame and comes up in the next.</summary>
        private void Press(OwnScreenHotkeys hotkeys, Key key)
        {
            _input.Press(key);
            hotkeys.Tick();
            _input.Press();
            hotkeys.Tick();
        }

        [Fact]
        public void OnTheMap_ItsKeyOpensIt_AndItsKeyOrEscapeClosesIt()
        {
            OwnScreenHotkeys hotkeys = Create();

            Press(hotkeys, Key.Slash);
            Assert.Equal(new[] { "opens" }, _did);

            Press(hotkeys, Key.Slash);
            Press(hotkeys, Key.Slash);
            Press(hotkeys, Key.Escape);
            Assert.Equal(new[] { "opens", "closes", "opens", "closes" }, _did);
        }

        /// <summary>A key a player chose is the mod's alone wherever it is asked, so it is asked only where it opens the list.</summary>
        [Fact]
        public void Elsewhere_ItsKeyIsNotEvenAsked()
        {
            _onTheMap = false;

            Press(Create(), Key.Slash);

            Assert.Empty(_did);
            Assert.DoesNotContain(Key.Slash, _input.AskedFor);
        }

        /// <summary>Under a menu the screens' own table opens it with the same key, in the same frame: that press is not the one that closes it.</summary>
        [Fact]
        public void TheKeyThatOpenedItFromAnotherTable_DoesNotCloseIt()
        {
            _onTheMap = false;
            OwnScreenHotkeys hotkeys = Create();
            hotkeys.Tick();
            _input.Press(Key.Slash);
            _screen.Toggle(); // the screens' table, which ticks first
            hotkeys.Tick();
            _input.Press();
            hotkeys.Tick();
            Assert.True(_screen.IsOpen);

            Press(hotkeys, Key.Slash);

            Assert.False(_screen.IsOpen);
        }

        /// <summary>With a key of the player's own on the map, Slash still goes on from it, as under every menu.</summary>
        [Fact]
        public void AKeyOfThePlayers_OpensIt_AndSlashClosesItAsWell()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            OwnScreenHotkeys hotkeys = Create(bindings);

            Press(hotkeys, Key.Slash);
            Assert.Empty(_did);

            Press(hotkeys, Key.N);
            Press(hotkeys, Key.N);
            Press(hotkeys, Key.N);
            Press(hotkeys, Key.Slash);
            Assert.Equal(new[] { "opens", "closes", "opens", "closes" }, _did);
        }

        /// <summary>
        /// Each key that closes it does so as it comes up, and not before: the screen's own, the one
        /// that goes on from it, and the back key. Until then the game would have the keyboard back
        /// with the key still down.
        /// </summary>
        [Theory]
        [InlineData(Key.N)]
        [InlineData(Key.Slash)]
        [InlineData(Key.Escape)]
        public void EachKeyThatClosesIt_DoesSoAsItComesUp(Key key)
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            OwnScreenHotkeys hotkeys = Create(bindings);
            Press(hotkeys, Key.N);

            _input.Press(key);
            hotkeys.Tick();
            Assert.True(_screen.IsOpen);

            _input.Press();
            hotkeys.Tick();
            Assert.False(_screen.IsOpen);
        }

        /// <summary>
        /// A key of the map's opens its screen on the campaign map, and where the player turned to
        /// the map from a menu that waits (round 158). Not under a screen that covers the map, nor
        /// beside a wait that lets some of its keys through.
        /// </summary>
        [Theory]
        [InlineData(true, MapKeysReach.Everything, true)]
        [InlineData(true, MapKeysReach.TurnedTo, true)]
        [InlineData(true, MapKeysReach.TimeAndLook, false)]
        [InlineData(true, MapKeysReach.Nothing, false)]
        [InlineData(false, MapKeysReach.Everything, false)]
        public void TheOpenMap_IsTheMapWithNoScreenOverIt(bool onTheMap, MapKeysReach reach, bool opens)
        {
            Func<bool> opensHere = OwnScreenHotkeys.OnTheOpenMap(new FakeGameLocation { IsOnCampaignMap = onTheMap }, () => reach);

            Assert.Equal(opens, opensHere());
        }

        /// <summary>
        /// Escape went down on the screen, and a dialog of the game came up before it was let go. The
        /// next Escape closes the dialog. When it comes up, it finds the screen, and leaves it open.
        /// </summary>
        [Fact]
        public void APressThatADialogTookOver_DoesNotCloseItLater()
        {
            OwnScreenHotkeys hotkeys = Create();
            Press(hotkeys, Key.Slash);
            _input.Press(Key.Escape);
            hotkeys.Tick();
            _host.DialogOnTop = true;
            _input.Press();
            hotkeys.Tick();

            _input.Press(Key.Escape);
            hotkeys.Tick();
            _host.DialogOnTop = false;
            _input.Press();
            hotkeys.Tick();

            Assert.True(_screen.IsOpen);
        }

        /// <summary>What a row closes the screen for comes after the close, and only where it was the row that closed it.</summary>
        [Fact]
        public void ARowThatClosesIt_HasItsWorkDoneAfterwards()
        {
            OwnScreenHotkeys hotkeys = Create();
            Press(hotkeys, Key.Slash);
            _input.Press(Key.Space);
            _screen.PressTheRow();
            hotkeys.Tick();
            Assert.Equal(new[] { "opens" }, _did);

            _input.Press();
            hotkeys.Tick();
            Assert.Equal(new[] { "opens", "closes", "the row's work" }, _did);
            Assert.False(_host.IsHeld);
        }

        /// <summary>
        /// Round 163: Left closes a screen that a row of a menu opened. It is a row's press like
        /// Space, so the screen waits until the key is up, whatever is held with it.
        /// </summary>
        [Theory]
        [InlineData(Key.Left)]
        [InlineData(Key.Left, Key.LeftShift)]
        [InlineData(Key.Left, Key.LeftControl)]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        public void ARowThatClosesIt_WaitsForTheKeyThatChoseIt(Key key, params Key[] held)
        {
            OwnScreenHotkeys hotkeys = Create();
            Press(hotkeys, Key.Slash);
            _input.Hold(held);
            _input.Press(key);
            _screen.PressTheRow();
            hotkeys.Tick();
            hotkeys.Tick();
            Assert.True(_screen.IsOpen);

            _input.Press();
            hotkeys.Tick();
            Assert.False(_screen.IsOpen);
        }

        /// <summary>What a row asked for ends with the close: the screen opens again, and stays.</summary>
        [Fact]
        public void AfterARowHasClosedIt_ItOpensAgain_AndStays()
        {
            OwnScreenHotkeys hotkeys = Create();
            Press(hotkeys, Key.Slash);
            _screen.PressTheRow();
            hotkeys.Tick();
            Assert.False(_screen.IsOpen);

            Press(hotkeys, Key.Slash);
            hotkeys.Tick();

            Assert.True(_screen.IsOpen);
            Assert.Equal(new[] { "opens", "closes", "the row's work", "opens" }, _did);
        }

        [Fact]
        public void WhereNoRowAskedForIt_NothingIsClosedAsAsked()
        {
            Press(Create(), Key.Slash);

            _screen.CloseAsAsked();

            Assert.True(_screen.IsOpen);
            Assert.Equal(new[] { "opens" }, _did);
        }

        [Fact]
        public void ClosedInAnotherWay_TheRowsWorkIsNotDone()
        {
            OwnScreenHotkeys hotkeys = Create();
            Press(hotkeys, Key.Slash);
            _screen.PressTheRow();

            _screen.Close();
            hotkeys.Tick();

            Assert.Equal(new[] { "opens", "closes" }, _did);
        }

        // ---- every key ----

        [Fact]
        public void EveryKey_AloneAndWithModifiers_OnTheMap()
        {
            KeySweep.AssertEveryKey(new[] { "Slash: opens" }, (key, held) => Pressed(isOpen: false, onTheMap: true, key, held));
        }

        [Fact]
        public void EveryKey_AloneAndWithModifiers_Elsewhere()
        {
            KeySweep.AssertEveryKey(Array.Empty<string>(), (key, held) => Pressed(isOpen: false, onTheMap: false, key, held));
        }

        [Fact]
        public void EveryKey_AloneAndWithModifiers_WhileItIsOpen()
        {
            KeySweep.AssertEveryKey(new[] { "Escape: closes", "Slash: closes" }, (key, held) => Pressed(isOpen: true, onTheMap: true, key, held));
        }

        // ---- a screen that a row of a menu opens (round 163) ----

        /// <summary>No key opens it, so none is asked while it is shut: each stays what it is for the menu.</summary>
        [Fact]
        public void WithoutAKeyOfItsOwn_NoKeyOpensIt_AndNoneIsAsked()
        {
            KeySweep.AssertEveryKey(Array.Empty<string>(), (key, held) => PressedWithoutAKey(isOpen: false, key, held));

            KeyTables.FromAMenu(_input, _screen).Tick();
            Assert.Empty(_input.AskedFor);
        }

        [Fact]
        public void WithoutAKeyOfItsOwn_EscapeAloneClosesIt()
        {
            KeySweep.AssertEveryKey(new[] { "Escape: closes" }, (key, held) => PressedWithoutAKey(isOpen: true, key, held));
        }

        private static string PressedWithoutAKey(bool isOpen, Key key, Key[] held)
        {
            var test = new OwnScreenHotkeysTests();
            return test.Pressed(KeyTables.FromAMenu(test._input, test._screen), isOpen, key, held);
        }

        /// <summary>One press at a table of its own, with the given keys held: what it did.</summary>
        private static string Pressed(bool isOpen, bool onTheMap, Key key, Key[] held)
        {
            var test = new OwnScreenHotkeysTests { _onTheMap = onTheMap };
            return test.Pressed(test.Create(), isOpen, key, held);
        }

        private string Pressed(OwnScreenHotkeys hotkeys, bool isOpen, Key key, Key[] held)
        {
            if (isOpen)
            {
                _screen.Toggle();
                hotkeys.Tick();
                _did.Clear();
            }

            _input.Hold(held);
            Press(hotkeys, key);
            return string.Join(", ", _did);
        }
    }
}
