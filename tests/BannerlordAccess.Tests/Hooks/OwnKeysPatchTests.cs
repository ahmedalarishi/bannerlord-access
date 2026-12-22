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
        private const string Asks = "This declines the offer. Enter declines it, Escape keeps it.";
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

        public OwnKeysPatchTests()
        {
            _log = new LogService(_sink);
            _view = new FakeView(_keyboard, _offer);
            _coordinator = new NarrationCoordinator(_reader, _registry, _log);
            _keys = KeyTables.Navigation(_coordinator, _keyboard);
        }

        public void Dispose()
        {
            PatchContext.Close();
            _harmony.UnpatchAll(_harmony.Id);
        }

        private static ScreenEscape Declines(string? question = Asks, string? whenGone = Declined) => new ScreenEscape(nameof(FakeOffer.Decline))
        {
            Question = question,
            WhenGone = whenGone,
            HeardIn = new[] { (typeof(FakeView).FullName!, "HandleInput"), (typeof(FakeView).FullName!, "IsEscaped") },
        };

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

        private void SomethingComesOverIt(FakeOverIt what, string? itsQuestion = null, bool isSuspended = false)
        {
            _registry.Register(typeof(FakeOverIt).FullName!, new ScreenDescriptor("Over it")
            {
                Escape = itsQuestion == null ? null : new ScreenEscape(nameof(FakeOverIt.Leave))
                {
                    Question = itsQuestion,
                    HeardIn = new[] { ("Its.Own.View", "HandleInput") },
                },
            }, overwrite: true);
            _coordinator.OnMovieLoaded("OverIt", what, isNavigationAvailable: () => !isSuspended);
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

        /// <summary>What was said since the last time this was asked.</summary>
        private string[] SaidNow()
        {
            string[] said = Said;
            _reader.Announced.Clear();
            return said;
        }

        private void AssertNoWarning() => Assert.DoesNotContain(_sink.Entries, entry => entry.Level >= LogLevel.Warning);

        // ---- without a question ----

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_runs_once_for_one_press_and_the_game_does_not_hear_the_key(bool theGameLooksFirst)
        {
            TheOfferComes(Declines(question: null));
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
            TheOfferComes(Declines(question: null));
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
            TheOfferComes(Declines(question: null));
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
            TheOfferComes(Declines(question: null));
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
            TheOfferComes(Declines(question: null));
            _offer.Closes = null;
            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt, itsQuestion: "Leave it?");
            _keys.Tick(Frame);
            SaidNow();

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(1, _offer.Declined);
            Assert.DoesNotContain("Leave it?", Said);
        }

        /// <summary>A talk that waits lies over the screen, for one. The keys go to the screen that is really in front, and so does this one.</summary>
        [Fact]
        public void Under_a_screen_that_is_suspended_the_key_is_the_mods_as_before()
        {
            TheOfferComes(Declines());
            SomethingComesOverIt(new FakeOverIt(), isSuspended: true);
            _keys.Tick(Frame);
            SaidNow();

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);

            Assert.Equal(new[] { Asks }, SaidNow());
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
            TheOfferComes(Declines(question: null));

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            _keys.Tick(Frame);

            Assert.Equal(new[] { Declined }, Said);
        }

        /// <summary>The question may still be read as Enter comes up, and the game may say something of its own while the screen closes: the first is cut off, and the second is heard before what the key came to.</summary>
        [Fact]
        public void What_was_being_read_is_cut_off_and_what_the_game_says_goes_first()
        {
            TheOfferComes(Declines(question: null));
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
            _registry.Register(typeof(FakeOffer).FullName!, new ScreenDescriptor("Offer") { Escape = Declines(question: null) });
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
            TheOfferComes(Declines(question: null));
            _offer.Closes = null;

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            _keys.Tick(Frame);
            _coordinator.OnMovieReleased(_offer);
            _keys.Tick(Frame);

            Assert.Equal(1, _offer.Declined);
            Assert.Empty(Said);
        }

        // ---- with a question ----

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void With_a_question_the_mod_asks_and_Enter_does_it(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());

            Press(Key.Escape);
            Assert.True(ItComesUp(theGameLooksFirst));
            Assert.Equal(new[] { Asks }, SaidNow());
            Assert.Equal(0, _offer.Declined);
            Assert.True(_coordinator.IsEscapeAsked);

            Press(Key.Enter);
            ItComesUp(theGameLooksFirst, theMapAsks: false);
            _keys.Tick(Frame);

            Assert.Equal(1, _offer.Declined);
            Assert.Equal(0, _offer.Accepted);
            Assert.Equal(new[] { Declined }, SaidNow());
            Assert.False(_coordinator.IsEscapeAsked);
            AssertNoWarning();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void With_a_question_a_second_Escape_keeps_things_as_they_are(bool theGameLooksFirst)
        {
            TheOfferComes(Declines());
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            SaidNow();

            Press(Key.Escape);
            Assert.True(ItComesUp(theGameLooksFirst));

            Assert.Equal(new[] { "Kept." }, SaidNow());
            Assert.Equal(0, _offer.Declined);
            Assert.False(_coordinator.IsEscapeAsked);

            Press(Key.Escape);
            ItComesUp(theGameLooksFirst);
            Assert.Equal(new[] { Asks }, SaidNow());
            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>Enter on "Accept" would marry the two. While the question is up it is the answer to it, whichever row is read.</summary>
        [Fact]
        public void While_it_is_asked_Enter_is_never_the_rows()
        {
            TheOfferComes(Declines());
            Press(Key.End);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);

            Press(Key.Enter);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Empty(_pressed);
            Assert.Equal(1, _offer.Declined);
        }

        /// <summary>The list is still, and every key of it says the question again.</summary>
        [Fact]
        public void While_it_is_asked_every_other_key_says_it_again()
        {
            TheOfferComes(Declines());
            Press(Key.End);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            SaidNow();

            foreach (Key key in new[] { Key.Up, Key.Space, Key.H, Key.U, Key.Slash, Key.Home })
            {
                Press(key);
                ItComesUp(theGameLooksFirst: true, theMapAsks: false);
                Assert.Equal(new[] { Asks }, SaidNow());
            }

            Assert.Empty(_pressed);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            SaidNow();
            Press(Key.Space);
            Assert.Equal(new[] { "Accept" }, _pressed); // the cursor stands where it stood
        }

        /// <summary>Something of the game's came over the screen. Back on it, the player is told its name and no question, so none is up.</summary>
        [Fact]
        public void A_question_that_was_covered_is_asked_no_longer()
        {
            TheOfferComes(Declines());
            Press(Key.End);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);

            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt);
            _keys.Tick(Frame);
            Assert.False(_coordinator.IsEscapeAsked);
            _coordinator.OnMovieReleased(overIt);
            _keys.Tick(Frame);

            Assert.False(_coordinator.IsEscapeAsked);
            Press(Key.Enter);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);
            Assert.Equal(new[] { "Accept" }, _pressed);
            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>It covers the screen between the Enter that goes down and the one that comes up.</summary>
        [Fact]
        public void An_answer_that_comes_up_on_another_screen_does_nothing()
        {
            TheOfferComes(Declines());
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            Press(Key.Enter);

            SomethingComesOverIt(new FakeOverIt());
            _keyboard.Press();
            _keys.Tick(Frame);

            Assert.Equal(0, _offer.Declined);
        }

        /// <summary>Enter goes down on this screen's question, and is still held while the screen over it asks its own.</summary>
        [Fact]
        public void An_answer_never_does_what_another_screen_asks_about()
        {
            TheOfferComes(Declines());
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true);
            Press(Key.Enter);
            _keyboard.Hold(Key.Enter);
            var overIt = new FakeOverIt();
            SomethingComesOverIt(overIt, itsQuestion: "Leave it?");
            _keyboard.Press(Key.Escape);
            _keys.Tick(Frame);
            _coordinator.NoteEscapeReleasedOn(overIt);
            Assert.True(_coordinator.IsEscapeAsked, "The screen over it asks now.");

            _keyboard.LetGo(Key.Enter);
            _keyboard.Press();
            _keys.Tick(Frame);

            Assert.Equal(0, overIt.Left);
            Assert.Equal(0, _offer.Declined);
            Assert.True(_coordinator.IsEscapeAsked);
        }

        [Fact]
        public void Where_the_method_fails_after_the_question_the_player_is_told()
        {
            TheOfferComes(new ScreenEscape("NoSuchMethod") { Question = Asks, HeardIn = new[] { (typeof(FakeView).FullName!, "HandleInput") } });
            Press(Key.Escape);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);
            SaidNow();

            Press(Key.Enter);
            ItComesUp(theGameLooksFirst: true, theMapAsks: false);

            Assert.Equal(new[] { "That did not work." }, SaidNow());
            Assert.Equal(0, _offer.Accepted);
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
