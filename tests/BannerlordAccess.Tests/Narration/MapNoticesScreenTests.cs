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
    /// The list of the campaign map's notices (round 158, the owner's wish): Slash opens it,
    /// Space is the game's click on one, and U puts one away. It is a screen of the mod's own,
    /// as the options are, with the keyboard to itself and the time standing still. These tests
    /// run it through the mod's own key tables, over notices that the test puts on the map.
    /// </summary>
    public class MapNoticesScreenTests
    {
        private const string TheHint = "Up and Down browse. Space opens a notice, U puts it away. Escape closes.";

        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeMapNotices _notices = new FakeMapNotices();
        private readonly KeyModes _modes = new KeyModes();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly OwnScreenHotkeys _ownKeys;
        private readonly MapNoticesScreen _screen;
        private readonly List<string?> _theCameraTurnsTo = new List<string?>();
        private readonly List<string> _theScreenBeginsAt = new List<string>();
        private string? _inTheWay;

        public MapNoticesScreenTests()
        {
            var log = new LogService(_sink);
            _registry.Register(typeof(MapNoticesScreen).FullName!, MapNoticesScreen.CreateDescriptor());
            _registry.Register(typeof(AScreenOfTheGames).FullName!, new ScreenDescriptor("Pause menu"));
            _coordinator = new NarrationCoordinator(_speech, _registry, log);
            _keys = KeyTables.Navigation(_coordinator, _input, new KeyBindings(KeyActions.All), _modes);
            _screen = new MapNoticesScreen(
                _notices,
                new KeyQuestion(_input, _modes),
                _theCameraTurnsTo.Add,
                _theScreenBeginsAt.Add,
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("MapNotices", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                () => _inTheWay,
                () => _coordinator.IsOnTop(_screen!));
            _ownKeys = KeyTables.MapNotices(_input, _screen, modes: _modes);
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

        /// <summary>A key goes down in one frame and comes up in the next.</summary>
        private void Press(Key key)
        {
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
        }

        /// <summary>What a press says, from the key's own frame to the one after it is up.</summary>
        private List<string> SaidBy(Key key)
        {
            int before = _speech.Announced.Count;
            Press(key);
            Frame();
            return _speech.Announced.Skip(before).Select(line => line.Text).ToList();
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        private MapNotice ADecision() => _notices.Add(MapNoticeKinds.Decision, "Owner of Vostrum", "Owner of Vostrum");

        private MapNotice ARansom() => _notices.Add("RansomOfferMapNotification", "Ransom Offer", "A courier waits.");

        private MapNotice AWar() => _notices.Add("WarMapNotification", "Declaration of War", "War was declared.");

        /// <summary>A castle is the player's now: the game's click turns the camera to it.</summary>
        private void AFief() => _notices.Add("SettlementOwnerChangedMapNotification", "New owner", "Sestadaim Castle is yours.").PlaceId = "castle_S5";

        private MapNotice ASiege() => _notices.Add("SettlementUnderSiegeMapNotification", "Siege", "Your castle is besieged.");

        // ---- opening and closing ----

        [Fact]
        public void SlashOpensIt_WithTheKeyboardToItself_AndSaysHowManyAndTheKeys()
        {
            AWar();
            ARansom();
            ADecision();

            Press(Key.Slash);

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal("The notices", _host.AskedFor);
            Assert.Equal(new[] { "Notices. 3, the newest first. " + TheHint }, _speech.Announced.Select(line => line.Text));
        }

        [Fact]
        public void WithNoNotice_ItSaysSo_AndTakesNothing()
        {
            Press(Key.Slash);

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
            Assert.Equal(new[] { "No notices." }, _speech.Announced.Select(line => line.Text));
            Assert.Equal(AnnouncementPriority.Interrupt, _speech.Announced.Single().Priority);
        }

        [Fact]
        public void WhereTheNoticesCannotBeRead_ItSaysThat_AndNotThatThereAreNone()
        {
            _notices.CanBeRead = false;

            Press(Key.Slash);

            Assert.False(_screen.IsOpen);
            Assert.Equal("Notices not available.", LastSpoken);
        }

        [Fact]
        public void SomethingElseOfTheModsMayRefuseIt()
        {
            _inTheWay = "Close the options first.";

            Press(Key.Slash);

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
            Assert.Equal("Close the options first.", LastSpoken);
        }

        [Theory]
        [InlineData(Key.Slash)]
        [InlineData(Key.Escape)]
        public void SlashAndEscapeCloseIt_AsTheKeyComesUp_AndTheKeyboardIsTheGamesAgain(Key key)
        {
            AWar();
            Press(Key.Slash);

            _input.Press(key);
            Frame();
            Assert.True(_screen.IsOpen);

            _input.Press();
            Frame();
            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal(1, _host.Released);
            Assert.Equal("Notices closed.", LastSpoken);
            Assert.False(_coordinator.HasFocusedNavigation);
        }

        // ---- the rows ----

        [Fact]
        public void TheRowsAreTheNotices_TheNewestFirst_EachWithItsTitleAndText()
        {
            AWar();
            ARansom();
            ADecision();
            Press(Key.Slash);

            Assert.Equal(new[] { "Decision: Owner of Vostrum. 1 of 3" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Ransom Offer. A courier waits. 2 of 3" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Declaration of War. War was declared. 3 of 3" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "3, the newest first." }, SaidBy(Key.Home));
        }

        /// <summary>One that comes stands above the others, and the player stays on theirs.</summary>
        [Fact]
        public void ANoticeThatComesWhileItIsOpen_IsInTheList()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
            Assert.Equal("Declaration of War. War was declared. 1 of 1", LastSpoken);

            ADecision();

            Assert.Equal(new[] { "Decision: Owner of Vostrum. 1 of 2" }, SaidBy(Key.Up));
        }

        [Fact]
        public void ANoticeThatEndsByItself_LeavesTheList_AndTheOneInItsPlaceIsSaid()
        {
            AWar();
            MapNotice siege = ASiege();
            Press(Key.Slash);
            Press(Key.Down);
            Assert.Equal("Siege. Your castle is besieged. 1 of 2", LastSpoken);

            _notices.End(siege);
            Frame();

            Assert.Equal("Declaration of War. War was declared. 1 of 1", LastSpoken);
            Assert.Equal(new[] { "Declaration of War. War was declared. 1 of 1" }, SaidBy(Key.Down));
        }

        // ---- Space: the game's click ----

        /// <summary>
        /// The list closes first, so that what the click opens has the keyboard, and the game its
        /// time. The key has to be up by then, or it would come up in what opens.
        /// </summary>
        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.Enter)]
        public void SpaceOpensTheNotice_OnceTheListHasClosed(Key key)
        {
            AWar();
            ARansom();
            var asItOpened = new List<bool>();
            _notices.Then = () => asItOpened.Add(_host.IsHeld || _screen.IsOpen);
            Press(Key.Slash);
            Press(Key.Down);

            _input.Hold(key);
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
            Assert.True(_screen.IsOpen);
            Assert.Empty(_notices.Opened);

            _input.LetGo(key);
            _input.Press();
            Frame();
            Assert.False(_screen.IsOpen);
            Assert.Equal(new[] { "Ransom Offer" }, _notices.Opened);
            Assert.Equal(new[] { false }, asItOpened);
            Assert.Equal("Notices closed.", LastSpoken);
        }

        /// <summary>Round 162: the place that the game's click turns the camera to is handed on, after that click. A notice that opens a screen has none.</summary>
        [Fact]
        public void ThePlaceThatTheClickTurnsTheCameraTo_IsHandedOn_AfterTheClick()
        {
            AFief();
            _notices.Then = () => Assert.Empty(_theCameraTurnsTo);
            Press(Key.Slash);
            Press(Key.Down);

            Press(Key.Space);

            Assert.Equal(new[] { "New owner" }, _notices.Opened);
            Assert.Equal(new[] { "castle_S5" }, _theCameraTurnsTo);

            _notices.Then = null;
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
            Press(Key.Space);

            Assert.Equal(new[] { "New owner", "Declaration of War" }, _notices.Opened);
            Assert.Equal(new[] { "castle_S5" }, _theCameraTurnsTo);
        }

        /// <summary>
        /// The click on a new army's notice turns the camera too, to its leader's party, which is no
        /// place. That is handed on as well, without one: the notice stays in the list, and a second
        /// click on it sends the camera where it is already.
        /// </summary>
        [Fact]
        public void AClickThatTurnsTheCameraToNoPlace_IsHandedOnToo_EachTime()
        {
            _notices.Add("ArmyCreationMapNotification", "Army", "An army gathers.");
            for (int click = 0; click < 2; click++)
            {
                Press(Key.Slash);
                Press(Key.Down);
                Press(Key.Space);
            }

            Assert.Equal(new[] { "Army", "Army" }, _notices.Opened);
            Assert.Equal(new string?[] { null, null }, _theCameraTurnsTo);
        }

        /// <summary>Where the camera does not turn, no place is turned to: the click failed, or a menu holds the camera where it is.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereTheCameraStays_NoPlaceIsHandedOn(bool underAMenu)
        {
            MapNotice notice = _notices.Add("BloodFeudClanMemberCapturedMapNotification", "Captured", "They hold one of yours.");
            notice.PlaceId = "castle_S5";
            notice.IsUnderAMenu = underAMenu;
            _notices.TheGameActs = underAMenu;
            Press(Key.Slash);
            Press(Key.Down);

            Press(Key.Space);

            Assert.False(_screen.IsOpen);
            Assert.Equal(underAMenu ? 1 : 0, _notices.Opened.Count);
            Assert.Empty(_theCameraTurnsTo);
        }

        /// <summary>Round 162, the owner's wish: the notice of a trait opens the character sheet at its traits. Any other notice opens its screen at the top.</summary>
        [Theory]
        [InlineData("TraitChangedMapNotification", true, new[] { "Traits" })]
        [InlineData("TraitChangedMapNotification", false, new string[0])]
        [InlineData("WarMapNotification", true, new string[0])]
        public void WhatANoticeIsAbout_IsWhereItsScreenBegins(string kind, bool theGameOpensIt, string[] headings)
        {
            _notices.Add(kind, "The notice", "It tells something.");
            _notices.TheGameActs = theGameOpensIt;
            _notices.Then = () => Assert.Empty(_theScreenBeginsAt);
            Press(Key.Slash);
            Press(Key.Down);

            Press(Key.Space);

            Assert.False(_screen.IsOpen);
            Assert.Equal(headings, _theScreenBeginsAt);
        }

        [Fact]
        public void ANoticeWithNothingBehindIt_SaysSo_AndTheListStays()
        {
            _notices.Add("BloodFeudStartedMapNotification", "Blood Feud", "It has begun.");
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "No action here." }, SaidBy(Key.Space));
            Assert.True(_screen.IsOpen);
            Assert.Empty(_notices.Opened);
        }

        /// <summary>A war of a clan that belongs to no kingdom: the game has no kingdom screen for it, and its click does nothing.</summary>
        [Fact]
        public void AWarWithoutAKingdom_HasNothingBehindIt()
        {
            AWar().IsWithoutAKingdom = true;
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "No action here." }, SaidBy(Key.Space));
            Assert.True(_screen.IsOpen);
            Assert.Empty(_notices.Opened);
        }

        [Fact]
        public void ANoticeThatTheGameDoesNotOpen_SaysSo()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
            _notices.TheGameActs = false;

            Assert.Equal(new[] { "Notices closed.", "The notice could not be opened." }, SaidBy(Key.Space));
        }

        /// <summary>Between the press and the key's release something of the game's came up: the click is not made into it.</summary>
        [Fact]
        public void WhereTheListIsClosedForAnotherReason_NothingIsOpened()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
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

            Assert.Empty(_notices.Opened);
        }

        /// <summary>And the next list does not remember it.</summary>
        [Fact]
        public void ANoticeThatWasNotOpened_IsForgotten()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
            _input.Press(Key.Space);
            Frame();
            _host.Lose = true;
            _screen.Tick();
            Assert.False(_screen.IsOpen);
            _host.Lose = false;
            _input.Press();
            Frame();

            Press(Key.Slash);
            Assert.True(_screen.IsOpen);
            Press(Key.Escape);

            Assert.Empty(_notices.Opened);
        }

        // ---- U: put away ----

        [Fact]
        public void UPutsANoticeAway_AndTheOneInItsPlaceIsSaid()
        {
            ARansom();
            AWar();
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "Put away.", "Ransom Offer. A courier waits. 1 of 1" }, SaidBy(Key.U));

            Assert.Equal(new[] { "Declaration of War" }, _notices.PutAwayOnes);
            Assert.True(_screen.IsOpen);
            Assert.Equal(AnnouncementPriority.Interrupt, _speech.Announced[_speech.Announced.Count - 2].Priority);
            Assert.Equal(AnnouncementPriority.High, _speech.Announced[_speech.Announced.Count - 1].Priority);
        }

        [Fact]
        public void WithTheLastOnePutAway_TheListSaysThatThereAreNone_AndStaysUntilEscape()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "Put away.", "No notices. Escape closes." }, SaidBy(Key.U));
            Assert.True(_screen.IsOpen);
            Assert.Equal(new[] { "No notices. Escape closes." }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Notices closed." }, SaidBy(Key.Escape));
            Assert.False(_host.IsHeld);
        }

        [Fact]
        public void UOnAnOffer_AsksFirst_AndEnterPutsItAway()
        {
            AWar();
            ARansom();
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "Putting this away declines the offer. Enter puts it away, Escape keeps it." }, SaidBy(Key.U));
            Assert.Empty(_notices.PutAwayOnes);

            Assert.Equal(new[] { "Put away.", "Declaration of War. War was declared. 1 of 1" }, SaidBy(Key.Enter));
            Assert.Equal(new[] { "Ransom Offer" }, _notices.PutAwayOnes);
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void EscapeKeepsTheOffer_AndTheListStaysOpen()
        {
            ARansom();
            Press(Key.Slash);
            Press(Key.Down);
            Press(Key.U);

            Assert.Equal(new[] { "Kept." }, SaidBy(Key.Escape));

            Assert.Empty(_notices.PutAwayOnes);
            Assert.True(_screen.IsOpen);
            Assert.Equal(new[] { "Ransom Offer. A courier waits. 1 of 1" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Notices closed." }, SaidBy(Key.Escape));
        }

        /// <summary>No other key moves on, opens or closes while the question waits.</summary>
        [Theory]
        [InlineData(Key.Down)]
        [InlineData(Key.Space)]
        [InlineData(Key.U)]
        [InlineData(Key.Slash)]
        public void WhileItAsks_AnyOtherKeySaysTheQuestionAgain(Key key)
        {
            AWar();
            ARansom();
            Press(Key.Slash);
            Press(Key.Down);
            Press(Key.U);

            Assert.Equal(new[] { "Putting this away declines the offer. Enter puts it away, Escape keeps it." }, SaidBy(key));

            Assert.True(_screen.IsOpen);
            Assert.Empty(_notices.PutAwayOnes);
            Assert.Empty(_notices.Opened);
        }

        /// <summary>The game keeps two kinds on the map until they are opened, and its own right click does nothing on them.</summary>
        [Fact]
        public void UOnANoticeThatHasToBeOpened_SaysSo()
        {
            _notices.Add("EducationMapNotification", "Education", "Your child waits.").HasToBeOpened = true;
            Press(Key.Slash);
            Press(Key.Down);

            Assert.Equal(new[] { "This one has to be opened." }, SaidBy(Key.U));

            Assert.Empty(_notices.PutAwayOnes);
        }

        [Fact]
        public void ANoticeThatTheGameDoesNotPutAway_SaysSo_AndStaysInTheList()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Down);
            _notices.TheGameActs = false;

            Assert.Equal(new[] { "The notice could not be put away." }, SaidBy(Key.U));
            Assert.Equal(new[] { "Declaration of War. War was declared. 1 of 1" }, SaidBy(Key.Down));
        }

        /// <summary>Whatever closes the list ends the question too: a mod whose keys all rest would be silent for good.</summary>
        [Fact]
        public void WhereTheListClosesUnderItsQuestion_TheModsKeysActAgain()
        {
            ARansom();
            Press(Key.Slash);
            Press(Key.Down);
            Press(Key.U);
            Assert.True(_modes.IsChoosingAKey);

            _host.Lose = true;
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_modes.IsChoosingAKey);
            Assert.Empty(_notices.PutAwayOnes);
        }

        // ---- the log ----

        [Fact]
        public void TheLogSaysWhenItOpenedAndClosed()
        {
            AWar();
            Press(Key.Slash);
            Press(Key.Slash);

            Assert.Equal(
                new[] { "List of notices opened.", "List of notices closed." },
                _sink.Entries.Select(entry => entry.Message).Where(line => line.StartsWith("List of notices", StringComparison.Ordinal)));
        }
    }
}
