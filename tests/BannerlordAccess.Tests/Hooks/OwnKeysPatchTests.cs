using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Hooks.HarmonyPatches;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using HarmonyLib;
using Xunit;

namespace BannerlordAccess.Tests.Hooks
{
    /// <summary>
    /// Escape on a screen of the game's that has one of the mod's (round 160, ScreenEscape), from
    /// the key to the words. The patch is put on by the Harmony library itself, over a view of
    /// the test's own that hears its keys as the game's do: in a method of its own at each frame,
    /// and in one that the map asks. Neither the mod nor the game is known to look first in a
    /// frame, so what is held here is held in both orders.
    /// </summary>
    [Collection(PatchContextCollection.Name)]
    public sealed class OwnKeysPatchTests : IDisposable
    {
        private const string Declined = "Offer declined.";
        private const float Frame = 1f / 60f;

        /// <summary>The screen's view model.</summary>
        private sealed class FakeOffer
        {
            public int Accepted { get; private set; }

            public int Declined { get; private set; }

            public Action? Closes { get; set; }

            public void Accept() => Accepted++;

            public void Decline()
            {
                Declined++;
                Closes?.Invoke();
            }
        }

        /// <summary>The game's view of it, with its two ways to hear a key.</summary>
        private sealed class FakeView
        {
            private readonly IInputSource _keyboard;
            private FakeOffer? _dataSource;

            public FakeView(IInputSource keyboard, FakeOffer offer)
            {
                _keyboard = keyboard;
                _dataSource = offer;
            }

            /// <summary>A controller's cancel button, which the game reads under the same name as Escape.</summary>
            public bool AControllerCancels { get; set; }

            public bool OpensItsEncyclopedia { get; private set; }

            public void Tick() => HandleInput();

            public bool IsItEscaped() => IsEscaped();

            public void IsGone() => _dataSource = null;

            [MethodImpl(MethodImplOptions.NoInlining)]
            private void HandleInput()
            {
                if (_dataSource == null)
                {
                    return;
                }

                if (_keyboard.IsKeyPressed(Key.N))
                {
                    OpensItsEncyclopedia = true;
                }
                else if (_keyboard.IsKeyReleased(Key.Enter))
                {
                    _dataSource.Accept();
                }
                else if (_keyboard.IsKeyReleased(Key.Escape) || AControllerCancels)
                {
                    _dataSource.Decline();
                }
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private bool IsEscaped()
            {
                _dataSource?.Decline();
                return true;
            }
        }

        private sealed class FakeOverIt
        {
            public int Left { get; private set; }

            public void Leave() => Left++;
        }

        private readonly Harmony _harmony = new Harmony("bannerlordaccess.tests.ownkeys." + Guid.NewGuid().ToString("N"));
        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeOffer _offer = new FakeOffer();
        private readonly FakeView _view;
        private readonly LogService _log;
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly List<string> _pressed = new List<string>();

        /// <summary>Whether the game's menu opens when it is asked to.</summary>
        private bool _doesTheMenuOpen = true;
        private int _menusOpened;

        public OwnKeysPatchTests()
        {
            _log = new LogService(_sink);
            _view = new FakeView(_keyboard, _offer);
            _coordinator = new NarrationCoordinator(_reader, _registry, _log, openTheGamesMenu: () =>
            {
                _menusOpened++;
                TheMenuComes?.Invoke();
                return _doesTheMenuOpen;
            });
            _keys = KeyTables.Navigation(_coordinator, _keyboard);
        }

        public void Dispose()
        {
            PatchContext.Close();
            _harmony.UnpatchAll(_harmony.Id);
        }

        /// <summary>What else happens as the game's menu opens: its screen comes, for one.</summary>
        private Action? TheMenuComes { get; set; }

        private static ScreenEscape Declines() => new ScreenEscape(nameof(FakeOffer.Decline))
        {
            WhenGone = Declined,
            HeardIn = new[] { (typeof(FakeView).FullName!, "HandleInput"), (typeof(FakeView).FullName!, "IsEscaped") },
        };

        private static ScreenEscape OpensTheMenu() =>
            ScreenEscape.OpensTheGamesMenu((typeof(FakeView).FullName!, "HandleInput"), (typeof(FakeView).FullName!, "IsEscaped"));

        private void TheOfferComes(ScreenEscape? escape, bool enterIsTheGames = false)
        {
            _registry.Register(typeof(FakeOffer).FullName!, new ScreenDescriptor("Offer")
            {
                SuppressEnterActivation = enterIsTheGames,
                CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
                {
                    new PanelRow(() => "Ira", identity: "ira"),
                    new PanelRow(() => "Accept", identity: "accept", activateForResult: () =>
                    {
                        _pressed.Add("Accept");
                        return "Offer accepted.";
                    }),
                }),
                Escape = escape,
            });
            _coordinator.OnMovieLoaded("Offer", _offer);
            _offer.Closes = () =>
            {
                _view.IsGone();
                _coordinator.OnMovieReleased(_offer);
            };
            PatchContext.Open(_log, _coordinator, null, null, KeyTables.ForThePatches(_keyboard));
            OwnKeysPatch.Apply(_harmony, _registry.OwnEscapes, _log);
            _keys.Tick(Frame);
            _reader.Announced.Clear();
        }

        private void SomethingComesOverIt(FakeOverIt what, bool hasItsOwnEscape = false, bool isSuspended = false)
        {
            _registry.Register(typeof(FakeOverIt).FullName!, new ScreenDescriptor("Over it")
            {
                Escape = hasItsOwnEscape ? new ScreenEscape(nameof(FakeOverIt.Leave)) { HeardIn = new[] { ("Its.Own.View", "HandleInput") } } : null,
            }, overwrite: true);
            _coordinator.OnMovieLoaded("OverIt", what, isNavigationAvailable: () => !isSuspended);
        }

        private sealed class FakeNotice
        {
            public bool IsShown { get; set; } = true;

            public void Close()
            {
            }
        }

        private FakeNotice AStoryNoticeComes()
        {
            _registry.Register(typeof(FakeNotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                OverlayModalProperty = nameof(FakeNotice.IsShown),
                OverlayActivateMethod = nameof(FakeNotice.Close),
                OverlayComposer = (_, __) => "The notice.",
            });
            var notice = new FakeNotice();
            _coordinator.OnMovieLoaded("Notice", notice);
            return notice;
        }

        private void Press(Key key)
        {
            _keyboard.Press(key);
            _view.Tick();
            _keys.Tick(Frame);
        }

        /// <summary>The key comes up: the view hears it, and the map asks the view, in either order with the mod's own table. Whether the map was told that it was heard.</summary>
        private bool ItComesUp(bool theGameLooksFirst, bool theMapAsks = true)
        {
            _keyboard.Press();
            if (!theGameLooksFirst)
            {
                _keys.Tick(Frame);
            }

            _view.Tick();
            bool heard = theMapAsks && _view.IsItEscaped();
            if (theGameLooksFirst)
            {
                _keys.Tick(Frame);
            }

            return heard;
        }

        private string[] Said => _reader.Announced.Select(line => line.Text).ToArray();

        private void AssertNoWarning() => Assert.DoesNotContain(_sink.Entries, entry => entry.Level >= LogLevel.Warning);

        // ---- a method of the screen's ----

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_runs_once_for_one_press_and_the_game_does_not_hear_the_key(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            _offer.Closes = null;

            Press(Key.Escape);
            Assert.Equal(0, _offer.Declined);

            Assert.True(ItComesUp(theGameLooksFirst), "The map is told that the key was heard, or it opens its own menu.");
            Assert.Equal(1, _offer.Declined);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            Assert.Equal(2, _offer.Declined);
            AssertNoWarning();
        }

        [Fact]
        public void Every_other_key_of_the_view_is_the_games_as_before()
        {
            TheOfferComes(Declines());

            Press(Key.N);

            Assert.True(_view.OpensItsEncyclopedia);
        }

        [Fact]
        public void A_controllers_cancel_is_the_games_as_before()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;

            _view.AControllerCancels = true;
            _view.Tick();

            Assert.Equal(1, _offer.Declined);
            Assert.Empty(Said);
        }

        /// <summary>The key went down on another screen, and this one is in front as it comes up: it is nobody's, and the game must not decline with it either.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_press_that_began_elsewhere_does_nothing_here(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt);
            _keys.Tick(Frame);

            Press(Key.Escape);
            _coordinator.OnMovieReleased(overIt);

            Assert.True(ItComesUp(theGameLooksFirst));
            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>A press went down here and came up under another screen. The next one goes down on that other screen: the first is over then, and does not stand in for it.</summary>
        [Fact]
        public void A_press_that_never_came_up_here_is_not_taken_for_a_later_one()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            Press(Key.Escape);
            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);
            int before = _offer.Declined;

            Press(Key.Escape);
            _coordinator.OnMovieReleased(overIt);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(before, _offer.Declined);
        }

        /// <summary>The game's own menu lies over the screen, for one: its Escape is the game's, which closes it.</summary>
        [Fact]
        public void Under_another_screen_the_key_goes_on_to_the_game()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            SomethingComesOverIt(new FakeOverIt());
            _keys.Tick(Frame);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Declined); // by the view's own hand: nothing of the mod's ran
            Assert.DoesNotContain(Declined, Said);
        }

        /// <summary>The one over it has an Escape of the mod's too: this one's view asks for itself only.</summary>
        [Fact]
        public void Under_a_screen_with_an_Escape_of_the_mods_the_key_is_not_that_ones_here()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt, hasItsOwnEscape: true);
            _keys.Tick(Frame);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Declined);
            Assert.Equal(0, overIt.Left);
        }

        /// <summary>A talk that waits lies over the screen, for one. The keys go to the screen that is really in front, and so does this one.</summary>
        [Fact]
        public void Under_a_screen_that_is_suspended_the_key_is_the_mods_as_before()
        {
            TheOfferComes(OpensTheMenu());
            SomethingComesOverIt(new FakeOverIt(), isSuspended: true);
            _keys.Tick(Frame);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(1, _menusOpened);
        }

        /// <summary>
        /// One line of the key table acts in a frame, and this key is its last. Whatever else the
        /// frame is spent on, the press is noted, or its release would do nothing: the game does not
        /// hear it, and the mod knows of no press.
        /// </summary>
        [Theory]
        [InlineData("an arrow", Key.Down)]
        [InlineData("the screen's text", Key.Home)]
        [InlineData("a row's Space", Key.Space)]
        public void A_press_counts_whatever_else_its_frame_is_spent_on(string what, Key key)
        {
            Assert.NotEmpty(what);
            TheOfferComes(Declines());
            _offer.Closes = null;

            _keyboard.Press(Key.Escape, key);
            _view.Tick();
            _keys.Tick(Frame);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(1, _offer.Declined);
        }

        [Fact]
        public void A_press_counts_in_the_frame_in_which_the_objectives_are_read()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            _keyboard.Hold(Key.LeftControl);

            _keyboard.Press(Key.Escape, Key.O);
            _view.Tick();
            _keys.Tick(Frame);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(1, _offer.Declined);
        }

        /// <summary>Enter comes up on a row, and Escape goes down in the same frame: the row acts, and Escape does as it comes up.</summary>
        [Fact]
        public void A_press_counts_in_the_frame_in_which_a_rows_Enter_acts()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            Press(Key.End);
            Press(Key.Enter);

            Press(Key.Escape);
            Assert.Equal(new[] { "Accept" }, _pressed);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(1, _offer.Declined);
        }

        /// <summary>Both come up in one frame: neither press is lost.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_counts_beside_an_Enter_that_comes_up_with_it(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            Press(Key.End);
            _keyboard.Press(Key.Enter, Key.Escape);
            _view.Tick();
            _keys.Tick(Frame);

            ItComesUp(theGameLooksFirst);

            Assert.Equal(new[] { "Accept" }, _pressed);
            Assert.Equal(1, _offer.Declined);
            Assert.Equal(0, _offer.Accepted);
        }

        /// <summary>A story notice comes over the screen while the key is down, and has the keyboard as it comes up.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Under_a_story_notice_it_does_nothing_here(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            Press(Key.Escape);
            AStoryNoticeComes();

            Assert.True(ItComesUp(theGameLooksFirst), "The view does not hear it either: the key is the notice's.");

            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>It went down on a story notice, which is gone as it comes up: that very key may have closed it.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void What_went_down_on_a_story_notice_is_nothing_to_the_screen_behind_it(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            FakeNotice notice = AStoryNoticeComes();
            Press(Key.Escape);
            notice.IsShown = false;

            Assert.True(ItComesUp(theGameLooksFirst));

            Assert.Equal(0, _offer.Declined);
        }

        // ---- the game's menu ----

        /// <summary>The owner's word on an offer of marriage, which the game declines at any Escape: the menu opens in place of that, and what is declined is declined on its row.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_opens_the_games_menu_once_and_the_view_does_not_hear_the_key(bool theGameLooksFirst)
        {
            TheOfferComes(OpensTheMenu());

            Press(Key.Escape);
            Assert.Equal(0, _menusOpened);

            Assert.True(ItComesUp(theGameLooksFirst), "The map is told that the key was heard, or it opens its menu as well.");
            Assert.Equal(1, _menusOpened);
            Assert.Equal(0, _offer.Declined);
            Assert.Equal(1, _reader.StopCalls);
            Assert.Empty(Said);
            AssertNoWarning();
        }

        /// <summary>
        /// Over a menu of the map the game asks the view twice in one frame (MapState.OnTick, read
        /// from the game's code, v1.5.7). The first time brings the game's menu over the screen,
        /// under which the key would be the game's.
        /// </summary>
        [Fact]
        public void Asked_twice_in_the_frame_in_which_the_menu_comes_the_view_does_not_hear_the_key()
        {
            TheOfferComes(OpensTheMenu());
            var menu = new FakeOverIt();
            TheMenuComes = () => SomethingComesOverIt(menu);
            Press(Key.Escape);
            _keyboard.Press();

            _view.Tick();
            _view.Tick();
            Assert.True(_view.IsItEscaped());
            _keys.Tick(Frame);

            Assert.Equal(1, _menusOpened);
            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>The menu closes with an Escape of its own, and the screen is in front again. That key opens it no second time, and the next one does.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_Escape_that_closes_the_menu_is_nothing_to_the_screen(bool theGameLooksFirst)
        {
            TheOfferComes(OpensTheMenu());
            var menu = new FakeOverIt();
            TheMenuComes = () => SomethingComesOverIt(menu);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            _keys.Tick(Frame);

            Press(Key.Escape);
            _coordinator.OnMovieReleased(menu);
            Assert.True(ItComesUp(theGameLooksFirst));
            _keys.Tick(Frame);
            Assert.Equal(1, _menusOpened);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            Assert.Equal(2, _menusOpened);
            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>The map's own call is gone after an update, for one. The menu stands in for what the game does with the key, so the game does not get it back.</summary>
        [Fact]
        public void Where_the_menu_does_not_open_the_player_is_told_and_nothing_is_declined()
        {
            _doesTheMenuOpen = false;
            TheOfferComes(OpensTheMenu());

            Press(Key.Escape);
            Assert.True(ItComesUp(theGameLooksFirst: true));

            Assert.Equal(new[] { "That did not work." }, Said);
            Assert.Equal(0, _offer.Declined);
        }

        [Fact]
        public void A_screen_that_declares_none_leaves_the_key_to_the_game()
        {
            TheOfferComes(escape: null);
            OwnKeysPatch.Apply(_harmony, new[] { (typeof(FakeView).FullName!, "HandleInput") }, _log);
            _offer.Closes = null;

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Declined);
        }

        /// <summary>A method that the game no longer has: the player is not shut in, and the log names it.</summary>
        [Fact]
        public void Where_the_method_is_missing_the_key_goes_on_to_the_game()
        {
            TheOfferComes(new ScreenEscape("NoSuchMethod") { HeardIn = new[] { (typeof(FakeView).FullName!, "HandleInput") } });
            _offer.Closes = null;

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Declined);
            Assert.Contains(_sink.Entries, entry => entry.Level >= LogLevel.Warning && entry.Message.Contains("NoSuchMethod"));
        }

        // ---- once the screen has gone ----

        [Fact]
        public void What_it_came_to_is_said_once_the_screen_has_gone()
        {
            TheOfferComes(Declines());

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            _keys.Tick(Frame);

            Assert.Equal(new[] { Declined }, Said);
        }

        /// <summary>The screen may still be read as the key comes up, and the game may say something of its own while the screen closes: the first is cut off, and the second is heard before what the key came to.</summary>
        [Fact]
        public void What_was_being_read_is_cut_off_and_what_the_game_says_goes_first()
        {
            TheOfferComes(Declines());
            Action closes = _offer.Closes!;
            int cutOffBefore = 0;
            _offer.Closes = () =>
            {
                cutOffBefore = _reader.StopCalls;
                _reader.Announce("A line of the game's.");
                closes();
            };

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(1, cutOffBefore);
            Assert.Equal(1, _reader.StopCalls);
            Assert.Equal(new[] { ("A line of the game's.", AnnouncementPriority.Normal), (Declined, AnnouncementPriority.High) }, _reader.Announced);
        }

        /// <summary>A layer that the game tears down without a word to the mod: the mod finds the screen gone when it looks next, in the same frame or in the one after it.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_is_said_too_where_the_mod_has_to_find_the_screen_gone(bool theGameLooksFirst)
        {
            bool isAlive = true;
            _offer.Closes = () =>
            {
                isAlive = false;
                _view.IsGone();
            };
            _registry.Register(typeof(FakeOffer).FullName!, new ScreenDescriptor("Offer") { Escape = Declines() });
            _coordinator.OnMovieLoaded("Offer", _offer, isAlive: () => isAlive);
            PatchContext.Open(_log, _coordinator, null, null, KeyTables.ForThePatches(_keyboard));
            OwnKeysPatch.Apply(_harmony, _registry.OwnEscapes, _log);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            _keys.Tick(Frame);

            Assert.Equal(1, _offer.Declined);
            Assert.Single(Said, Declined);
        }

        /// <summary>A page back is no way out: the screen stays, and says its page itself. What closes it later, a mouse on the game's own button for one, says nothing of this.</summary>
        [Fact]
        public void Nothing_is_said_of_it_while_the_screen_stays_nor_when_something_else_closes_it_later()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            _keys.Tick(Frame);
            _coordinator.OnMovieReleased(_offer);
            _keys.Tick(Frame);

            Assert.Equal(1, _offer.Declined);
            Assert.Empty(Said);
        }

        // ---- the game's own Enter there ----

        /// <summary>The game accepts at any Enter. Where the mod's Enter acts on the rows, the view does not hear it.</summary>
        [Fact]
        public void The_views_own_Enter_is_held_back_where_the_mods_acts_on_the_rows()
        {
            TheOfferComes(Declines());
            Press(Key.Down);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Press(Key.Enter);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(0, _offer.Accepted);
            Assert.Empty(_pressed);
        }

        [Fact]
        public void The_views_own_Enter_goes_on_where_Enter_is_the_games()
        {
            TheOfferComes(Declines(), enterIsTheGames: true);

            Press(Key.Enter);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Accepted);
        }

        // ---- the patch itself ----

        /// <summary>After an update of the game's: the log says which method is gone, and the other is still held.</summary>
        [Fact]
        public void A_method_the_game_no_longer_has_is_named_in_the_log()
        {
            OwnKeysPatch.Apply(
                _harmony, new[] { (typeof(FakeView).FullName!, "NoSuchHandler"), ("No.Such.View", "HandleInput"), (typeof(FakeView).FullName!, "HandleInput") }, _log);

            string[] warnings = _sink.Entries.Where(entry => entry.Level >= LogLevel.Warning).Select(entry => entry.Message).ToArray();
            Assert.Equal(2, warnings.Length);
            Assert.Contains(warnings, warning => warning.Contains("NoSuchHandler"));
            Assert.Contains(warnings, warning => warning.Contains("No.Such.View"));
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Info && entry.Message == "The game's screens with an Escape of the mod's: 1 of 3 places are held.");
        }

        [Fact]
        public void The_game_has_its_keys_back_once_the_mod_is_unloaded()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            PatchContext.Close();

            _keyboard.Press(Key.Escape);
            _keyboard.Press();
            _view.Tick();

            Assert.Equal(1, _offer.Declined);
        }

        [Fact]
        public void A_fault_is_logged_and_leaves_the_game_its_keys()
        {
            TheOfferComes(Declines());
            _offer.Closes = null;
            PatchContext.Open(_log, _coordinator, null, null, KeyTables.ForThePatches(new FakeBrokenKeyboard()));

            _keyboard.Press(Key.Escape);
            _keyboard.Press();
            _view.Tick();

            Assert.Equal(1, _offer.Declined);
            Assert.Contains(_sink.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}
