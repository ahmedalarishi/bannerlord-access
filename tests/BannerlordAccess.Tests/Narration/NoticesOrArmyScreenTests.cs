using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What Slash opens while the player is in an army (round 160, the owner's choice): a short
    /// list of the two, the notices and the army's panel. These tests run it through the mod's own
    /// key tables, and only note what a row opens. The way to the two themselves, from the map and
    /// from a menu, is in ModRootTests.
    /// </summary>
    public class NoticesOrArmyScreenTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeMapNotices _notices = new FakeMapNotices();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly OwnScreenHotkeys _ownKeys;
        private readonly NoticesOrArmyScreen _screen;

        /// <summary>What a row opened, and whether the list still had the keyboard then.</summary>
        private readonly List<(string What, bool IsHeld)> _opened = new List<(string, bool)>();
        private string? _inTheWay;

        public NoticesOrArmyScreenTests()
        {
            var log = new LogService(new FakeLogSink());
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(NoticesOrArmyScreen).FullName!, NoticesOrArmyScreen.CreateDescriptor());
            registry.Register(typeof(AScreenOfTheGames).FullName!, new ScreenDescriptor("Pause menu"));
            _coordinator = new NarrationCoordinator(_speech, registry, log);
            _keys = KeyTables.Navigation(_coordinator, _input);
            _screen = new NoticesOrArmyScreen(
                _notices,
                () => _opened.Add(("notices", _host.IsHeld)),
                () => _opened.Add(("army", _host.IsHeld)),
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("NoticesOrArmy", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                () => _inTheWay,
                () => _coordinator.IsOnTop(_screen!));
            _ownKeys = KeyTables.MapNotices(_input, _screen);
        }

        private sealed class AScreenOfTheGames
        {
        }

        /// <summary>One frame of the game: the screens' keys, then the list's own.</summary>
        private void Frame()
        {
            _keys.Tick(1f / 60f);
            _ownKeys.Tick();
            _screen.Tick();
        }

        /// <summary>What a key says that goes down in one frame and comes up in the next.</summary>
        private List<string> SaidBy(Key key)
        {
            int before = _speech.Announced.Count;
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
            Frame();
            return _speech.Announced.Skip(before).Select(line => line.Text).ToList();
        }

        private void ThereAre(int notices)
        {
            for (int notice = 0; notice < notices; notice++)
            {
                _notices.Add("WarMapNotification", "Declaration of War", "War was declared.");
            }
        }

        [Fact]
        public void SlashOpensIt_WithTheKeyboardToItself_AndSaysTheKeys()
        {
            Assert.Equal(new[] { "Notices or army. Up and Down browse, Space opens. Escape closes." }, SaidBy(Key.Slash));

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal("The notices and the army", _host.AskedFor);
        }

        [Fact]
        public void SomethingElseOfTheModsMayRefuseIt()
        {
            _inTheWay = "Close the options first.";

            Assert.Equal(new[] { "Close the options first." }, SaidBy(Key.Slash));

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
        }

        /// <summary>Both rows stand there always, so that the way to each is the same every time.</summary>
        [Theory]
        [InlineData(0, "Notices, none, 1 of 2")]
        [InlineData(1, "Notices, 1, 1 of 2")]
        [InlineData(3, "Notices, 3, 1 of 2")]
        public void TheNoticesComeFirst_WithHowManyThereAre_AndThenTheArmy(int notices, string row)
        {
            ThereAre(notices);
            SaidBy(Key.Slash);

            Assert.Equal(new[] { row }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Army, 2 of 2" }, SaidBy(Key.Down));
        }

        /// <summary>Time stands still meanwhile, but the game may put one up all the same.</summary>
        [Fact]
        public void ANoticeThatComesWhileItIsOpen_IsCounted()
        {
            SaidBy(Key.Slash);
            Assert.Equal(new[] { "Notices, none, 1 of 2" }, SaidBy(Key.Down));
            SaidBy(Key.Down);

            ThereAre(1);

            Assert.Equal(new[] { "Notices, 1, 1 of 2" }, SaidBy(Key.Up));
        }

        /// <summary>
        /// The short list closes first: only one screen of the mod's own has the keyboard at a time.
        /// It says nothing as it goes on, as what it opens says its name at once.
        /// </summary>
        [Theory]
        [InlineData(Key.Space, 1, "notices")]
        [InlineData(Key.Enter, 1, "notices")]
        [InlineData(Key.Space, 2, "army")]
        [InlineData(Key.Enter, 2, "army")]
        public void SpaceOrEnterOpensTheRow_OnceTheListHasClosed(Key key, int row, string what)
        {
            ThereAre(2);
            SaidBy(Key.Slash);
            for (int down = 0; down < row; down++)
            {
                SaidBy(Key.Down);
            }

            _input.Hold(key);
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
            Assert.True(_screen.IsOpen);
            Assert.Empty(_opened);
            int before = _speech.Announced.Count;

            _input.LetGo(key);
            _input.Press();
            Frame();
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.Equal(new[] { (what, false) }, _opened);
            Assert.Equal(before, _speech.Announced.Count);
        }

        [Theory]
        [InlineData(true, "No notices.")]
        [InlineData(false, "Notices not available.")]
        public void WhereThereIsNoNotice_ChoosingThemSaysSo_AndTheListStays(bool theyCanBeRead, string said)
        {
            _notices.CanBeRead = theyCanBeRead;
            SaidBy(Key.Slash);
            Assert.Equal(new[] { theyCanBeRead ? "Notices, none, 1 of 2" : "Notices, not available, 1 of 2" }, SaidBy(Key.Down));

            Assert.Equal(new[] { said }, SaidBy(Key.Space));
            Assert.Equal(new[] { said }, SaidBy(Key.Enter));

            Assert.True(_screen.IsOpen);
            Assert.Empty(_opened);
        }

        [Theory]
        [InlineData(Key.Slash)]
        [InlineData(Key.Escape)]
        public void SlashAndEscapeCloseIt_AndOpenNothing(Key key)
        {
            ThereAre(1);
            SaidBy(Key.Slash);
            SaidBy(Key.Down);

            Assert.Equal(new[] { "Closed." }, SaidBy(key));

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Empty(_opened);
        }

        /// <summary>Between the press and the key's release something of the game's came up: nothing is opened into it, then or later.</summary>
        [Fact]
        public void WhereItIsClosedForAnotherReason_NothingIsOpened()
        {
            SaidBy(Key.Slash);
            SaidBy(Key.End);
            _input.Hold(Key.Space);
            _input.Press(Key.Space);
            Frame();
            _coordinator.OnMovieLoaded("EscapeMenu", new AScreenOfTheGames(), () => true, () => true);
            _input.Press();
            Frame();
            Assert.False(_screen.IsOpen);

            _input.LetGo(Key.Space);
            _input.Press();
            Frame();
            Frame();

            Assert.Empty(_opened);
        }
    }
}
