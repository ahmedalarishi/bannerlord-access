using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Party screen rows (field round 59): troop rows name their upgrade targets
    /// inline ("8 ready to upgrade to Imperial Infantryman") so no extra key press
    /// is needed, and prisoner rows speak the game's real readiness counter
    /// ("3 recruitable now" / "none recruitable yet") instead of the misleading
    /// bare "recruitable" — IsRecruitablePrisoner only means "is a prisoner stack";
    /// actual readiness is IsTroopRecruitable + NumOfRecruitablePrisoners
    /// (decompile-verified v1.4.8). U recruits only when the game would.
    /// </summary>
    public class PartyRosterSourceTests : ScreenBuilderTests
    {
        /// <summary>What U says on a troop with two ways to go, where none was heard.</summary>
        private const string ToChoose =
            "This troop has 2 upgrade paths. Left and Right preview them, then U upgrades along the previewed path.";

        /// <summary>A screen with troops of yours, each "name, number", that the game can move.</summary>
        private static FakePartyScreen YourTroops(params (string Name, int Number)[] troops)
        {
            var screen = new FakePartyScreen();
            screen.MainPartyTroops.AddRange(troops.Select(troop => new FakePartyRow(troop.Name, troop.Number) { Screen = screen }));
            return screen;
        }

        /// <summary>The screen with a party of that name on its other side.</summary>
        private static FakePartyScreen Beside(string party, FakePartyScreen screen)
        {
            screen.PartyScreenLogic.LeftOwnerParty = new object();
            screen.OtherPartyNameLbl = party;
            return screen;
        }

        /// <summary>What a press of Space on the cursor's row says.</summary>
        private static string Space(ListNavigator navigator)
        {
            ActivationResult result = navigator.Activate();
            Assert.True(result.Speak);
            return result.Announcement;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")!;
        }

        /// <summary>
        /// Round 147, the owner's choice: while the game greys out Done, its Enter does nothing,
        /// and says why only in the button's tooltip. Under a popup of the screen's own, Enter
        /// closes the popup (GauntletPartyScreen and PartyVM, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void WhileDoneIsGrey_EnterSaysTheGamesReason_ButNotUnderAPopup()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1));
            var play = new ScreenInPlay(Descriptor(), screen, Log);
            Assert.Empty(play.SaidAtEnter());

            screen.IsDoneDisabled = true;
            screen.DoneHint.HintText = "Insufficient funds!";
            Assert.Equal(new[] { "Insufficient funds!" }, play.SaidAtEnter());

            screen.IsAnyPopUpOpen = true;
            Assert.Empty(play.SaidAtEnter());
        }

        /// <summary>
        /// Round 147, the owner's choice: Space says what was moved. The number is what the
        /// screen lost, whatever the key asked for: with Shift held the game moves five, and
        /// fewer where there are fewer.
        /// </summary>
        [Fact]
        public void SpaceSaysHowManyItMoved_AndOfWhat()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 8));
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(1));

            Assert.Equal("Moved one Imperial Archer.", Space(navigator));
            screen.AtOnce = 5;
            Assert.Equal("Moved 5 Imperial Archer.", Space(navigator));
            Assert.Equal("Moved 2 Imperial Archer.", Space(navigator));

            Assert.Equal(8, Assert.Single(screen.OtherPartyTroops).Number);
        }

        /// <summary>
        /// Round 147, the owner's choice: with Ctrl held Space moves the whole stack, as the
        /// game's own click does. Ctrl plus Space was the second key for U until then, and
        /// upgraded everybody who was ready.
        /// </summary>
        [Fact]
        public void CtrlSpaceMovesTheWholeStack_AndUUpgrades()
        {
            var screen = new FakePartyScreen();
            FakePartyRow recruits = TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman");
            var play = new ScreenInPlay(Descriptor(), screen, Log);
            play.SaidAt(Key.End);

            Assert.Equal(new[] { "Upgraded one." }, play.SaidAt(Key.U));
            screen.AtOnce = int.MaxValue;
            Assert.Equal(new[] { "Moved 7 Imperial Recruit." }, play.SaidAt(Key.Space, Key.LeftControl));

            Assert.Equal(1, Assert.Single(recruits.Upgrades).Upgraded);
            Assert.Empty(screen.MainPartyTroops);
        }

        [Fact]
        public void AHeroIsMovedByName()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Gudra", 1));
            screen.MainPartyTroops[1].IsHero = true;
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(1));

            Assert.Equal("Moved Gudra.", Space(navigator));
        }

        /// <summary>
        /// Round 147, the owner's choice: Q and A take everybody, E and D give everybody, and
        /// the game says nothing at it. On the screen opened from the map, E sends all your
        /// troops away. The player is in the list and stays.
        /// </summary>
        [Fact]
        public void TheGamesKeysThatMoveEverybody_SayWhatTheyMoved()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 8), ("Imperial Recruit", 3));
            screen.MainPartyTroops[0].IsTroopTransferrable = false;
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 5) { Screen = screen });
            screen.MainPartyPrisoners.Add(new FakePartyRow("Sea Raider", 2) { Screen = screen });
            var play = new ScreenInPlay(Descriptor(), screen, Log);

            Assert.Equal(new[] { "All troops given. Yours: 1." }, play.SaidAtTheGames("ExecuteTransferAllMainTroops"));
            Assert.Equal(new[] { "All troops taken. Yours: 12." }, play.SaidAtTheGames("ExecuteTransferAllOtherTroops"));
            Assert.Equal(new[] { "All prisoners taken. Yours: 7." }, play.SaidAtTheGames("ExecuteTransferAllOtherPrisoners"));
            Assert.Equal(new[] { "All prisoners given. Yours: 0." }, play.SaidAtTheGames("ExecuteTransferAllMainPrisoners"));
        }

        /// <summary>Those who stay and could go by hand are counted too: there was no room for them, or they are locked.</summary>
        [Fact]
        public void WhereSomeStayWhoCouldGo_BothNumbersAreSaid()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 4));
            screen.MainPartyTroops[0].IsTroopTransferrable = false;
            screen.PartyScreenLogic.RightPartyMembersSizeLimit = 10;
            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 8) { Screen = screen });
            var play = new ScreenInPlay(Descriptor(), screen, Log);

            Assert.Equal(new[] { "5 troops taken, 3 left. Yours: 10." }, play.SaidAtTheGames("ExecuteTransferAllOtherTroops"));

            screen.MainPartyTroops[1].IsLocked = true;
            Assert.Equal(new[] { "5 troops given, 4 left. Yours: 5." }, play.SaidAtTheGames("ExecuteTransferAllMainTroops"));
        }

        /// <summary>The same troop can stand in all four lists; only the one it was taken from is counted.</summary>
        [Fact]
        public void OnlyTheListTheTroopLeftIsCounted()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Looter", 3));
            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 2) { Screen = screen });
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 4) { Screen = screen });
            screen.AtOnce = 5;
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);

            Assert.True(navigator.TryFocusIndex(2));
            Assert.Equal("Looter, 3, 3 of 4", navigator.ReadCurrent());
            Assert.Equal("Moved 3 Looter.", Space(navigator));

            Assert.Equal("Your prisoners, 4: Looter, 4, 3 of 3", navigator.MoveNext());
            Assert.Equal("Moved 4 Looter.", Space(navigator));
        }

        [Fact]
        public void WhereTheGameMovesNobody_SpaceDoesNotClaimIt()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 8));
            screen.AtOnce = 0;
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(1));

            Assert.Equal("Nothing moved.", Space(navigator));
        }

        // Round 147: their lists stand above yours, so the first one you give of a troop opens
        // a row up there. Held by its place alone, the cursor slid onto the row above its own,
        // unheard, and the next Space moved one of that troop.
        [Fact]
        public void WhenTheOneYouGiveOpensARowAbove_TheCursorStaysOnItsTroop()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 6), ("Imperial Recruit", 21));
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(1));
            Assert.Equal("Imperial Archer, 6, 2 of 3", navigator.ReadCurrent());

            navigator.Activate();
            Assert.Equal("Imperial Archer, 5, 3 of 4", navigator.ReadCurrent());

            navigator.Activate();
            Assert.Equal("Imperial Archer, 4, 3 of 4", navigator.ReadCurrent());
            Assert.Equal("Your troops, 26: Main Hero, 1, 2 of 4", navigator.MovePrevious());
            Assert.Equal("Dismiss, troops, 2: Imperial Archer, 2, 1 of 4", navigator.MovePrevious());
        }

        /// <summary>
        /// Round 147, the owner's choice: a list's first row says how many are in it and how
        /// many there is room for, and how many of them are wounded, as the heading on the
        /// screen does: "47/60 (45 + 2w)". It counts wounded prisoners as well
        /// (PartyVM.PopulatePartyListLabel, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void AListsFirstRow_SaysItsSizeAndItsRoom()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 6), ("Imperial Recruit", 21));
            screen.PartyScreenLogic.RightPartyMembersSizeLimit = 60;
            screen.PartyScreenLogic.RightPartyPrisonersSizeLimit = 10;
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 4) { IsPrisoner = true, WoundedCount = 3 });
            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 2));
            screen.OtherPartyTroops.Add(new FakePartyRow("Sea Raider", 5));
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Dismiss, troops, 7: Looter, 2", source.TextAt(0));
            Assert.Equal("Sea Raider, 5", source.TextAt(1));
            Assert.Equal("Your troops, 28 of 60: Main Hero, 1", source.TextAt(2));
            Assert.Equal("Your prisoners, 4 of 10, 3 wounded: Looter, 4", source.TextAt(5));

            screen.MainPartyTroops[1].WoundedCount = 2;
            screen.MainPartyTroops[2].WoundedCount = 1;
            Assert.Equal("Your troops, 28 of 60, 3 wounded: Main Hero, 1", source.TextAt(2));
        }

        /// <summary>The screen keeps the heading of an empty list. The room in it is worth a row; a bare zero is not.</summary>
        [Fact]
        public void AnEmptyListWithRoomInIt_HasAHeadingOfItsOwn()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1));
            screen.PartyScreenLogic.RightPartyPrisonersSizeLimit = 10;
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);

            Assert.True(navigator.TryFocusIndex(1));
            Assert.Equal("Your prisoners, 0 of 10, heading, 2 of 2", navigator.ReadCurrent());

            AssertEveryRowHasAnIdentityOfItsOwn(KnownScreens.CreatePartyRosterSource(screen, Log)!);
        }

        /// <summary>
        /// Where only troops are handled, as when a garrison gets some, the game fills the lists
        /// of prisoners too and the screen hides them, heading and all; where prisoners are sold
        /// it hides the troops (PartyVM.InitializeTroopLists and PartyHeaderToggleWidget, v1.5.7).
        /// </summary>
        [Fact]
        public void AListTheScreenHides_IsNotRead()
        {
            FakePartyScreen screen = Beside("Phasos's Party", YourTroops(("Main Hero", 1)));
            screen.OtherPartyTroops.Add(new FakePartyRow("Sea Raider", 5));
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 4));
            screen.PartyScreenLogic.LeftPartyPrisonersSizeLimit = 20;
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;
            Assert.Equal(
                new[] { "Phasos's Party, troops, 5: Sea Raider, 5", "Phasos's Party, prisoners, 0 of 20", "Your troops, 1: Main Hero, 1", "Your prisoners, 4: Looter, 4" },
                Enumerable.Range(0, source.Count()).Select(source.TextAt));

            screen.ArePrisonersRelevantOnCurrentMode = false;
            Assert.Equal(
                new[] { "Phasos's Party, 5: Sea Raider, 5", "Your troops, 1: Main Hero, 1" },
                Enumerable.Range(0, source.Count()).Select(source.TextAt));

            screen.ArePrisonersRelevantOnCurrentMode = true;
            screen.AreMembersRelevantOnCurrentMode = false;
            Assert.Equal(
                new[] { "Phasos's Party, 0 of 20", "Your prisoners, 4: Looter, 4" },
                Enumerable.Range(0, source.Count()).Select(source.TextAt));
        }

        /// <summary>
        /// Round 158: the other side was "their" everywhere, in a town of the player's own as
        /// well. The screen writes a name over it, and that is what its lists are called. Where
        /// both kinds are shown, the kind follows; where one is, the name tells it alone. Your
        /// own stay "yours", whatever the screen writes there.
        /// </summary>
        [Fact]
        public void TheOtherSide_HasTheNameTheScreenWritesOverIt()
        {
            FakePartyScreen screen = Beside("Garrison of Poros", YourTroops(("Main Hero", 1)));
            screen.PartyScreenLogic.LeftPartyMembersSizeLimit = 695;
            screen.OtherPartyTroops.Add(new FakePartyRow("Imperial Archer", 511) { WoundedCount = 34 });
            screen.ArePrisonersRelevantOnCurrentMode = false;
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;
            Assert.Equal(
                new[] { "Garrison of Poros, 511 of 695, 34 wounded: Imperial Archer, 511, 34 wounded", "Your troops, 1: Main Hero, 1" },
                Rows(source));

            screen.OtherPartyNameLbl = "Phasos's Party";
            screen.ArePrisonersRelevantOnCurrentMode = true;
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 12));
            Assert.Equal("Phasos's Party, troops, 511 of 695, 34 wounded: Imperial Archer, 511, 34 wounded", source.TextAt(0));
            Assert.Equal("Phasos's Party, prisoners, 12: Looter, 12", source.TextAt(1));
        }

        /// <summary>A name that only the opener gives is a name as well: a town's dungeon is "Prisoners of Poros", and no party.</summary>
        [Fact]
        public void ANameOfTheOpeners_IsTheSidesName()
        {
            FakePartyScreen screen = YourTroops();
            screen.OtherPartyNameLbl = "Prisoners of Poros";
            screen.PartyScreenLogic.LeftPartyName = new FakeTextObject("Prisoners of Poros");
            screen.PartyScreenLogic.LeftPartyPrisonersSizeLimit = 150;
            screen.AreMembersRelevantOnCurrentMode = false;
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal(new[] { "Prisoners of Poros, 0 of 150" }, Rows(source));
        }

        /// <summary>
        /// Round 158, the owner's choice: after a battle, and on the screen opened from the map,
        /// the other side is nobody's, and the screen writes "Dismiss" over it.
        /// </summary>
        [Fact]
        public void WhereTheOtherSideIsNobodys_ItIsCalledAsTheScreenCallsIt()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1));
            screen.PartyScreenLogic.LeftPartyName = new FakeTextObject(string.Empty);
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 694) { IsPrisoner = true, WoundedCount = 694 });
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Dismiss, prisoners, 694, 694 wounded: Looter, 694", source.TextAt(0));

            screen.OtherPartyNameLbl = "Ablegen";
            screen.PrisonersLabel = "Gefangene";
            Assert.Equal("Ablegen, gefangene, 694, 694 wounded: Looter, 694", source.TextAt(0));
        }

        /// <summary>
        /// For an alley of yours the game forgets to hand its name on, so the screen writes
        /// "Dismiss" there too, over troops that stay in the alley
        /// (PartyScreenHelper.OpenScreenForManagingAlley, read from the game's code, v1.5.7).
        /// Only one kind is shown then, and the screen's word for it says what is there.
        /// </summary>
        [Fact]
        public void WhereTheScreenHasOneKindAndNoName_TheKindIsTheName()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1));
            screen.ArePrisonersRelevantOnCurrentMode = false;
            screen.PartyScreenLogic.LeftPartyMembersSizeLimit = 11;
            screen.OtherPartyTroops.Add(new FakePartyRow("Imperial Archer", 5));
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Troops, 5 of 11: Imperial Archer, 5", source.TextAt(0));
        }

        /// <summary>A word that the game does not give leaves the mod's own, and never half a name.</summary>
        [Fact]
        public void WhereTheScreensWordsAreMissing_TheModsOwnStandIn()
        {
            FakePartyScreen screen = Beside(string.Empty, YourTroops());
            screen.OtherPartyTroops.Add(new FakePartyRow("Sea Raider", 5));
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 4));
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;
            Assert.Equal(new[] { "Their troops, 5: Sea Raider, 5", "Their prisoners, 4: Looter, 4" }, Rows(source));

            screen.OtherPartyNameLbl = "Phasos's Party";
            screen.PrisonersLabel = string.Empty;
            Assert.Equal(new[] { "Phasos's Party, troops, 5: Sea Raider, 5", "Their prisoners, 4: Looter, 4" }, Rows(source));
        }

        /// <summary>The names are read live, and a row is known by its list: a name that changes while the screen is open loses nobody's place.</summary>
        [Fact]
        public void WhenTheSidesNameChanges_TheCursorKeepsItsTroop()
        {
            FakePartyScreen screen = Beside("Garrison of Poros", YourTroops(("Main Hero", 1)));
            screen.OtherPartyTroops.Add(new FakePartyRow("Imperial Archer", 5));
            screen.OtherPartyTroops.Add(new FakePartyRow("Imperial Recruit", 6));
            screen.PartyScreenLogic.LeftPartyPrisonersSizeLimit = 150;
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);

            Assert.True(navigator.TryFocusIndex(1));
            screen.OtherPartyNameLbl = "Garrison of Ortysia";
            Assert.Equal("Imperial Recruit, 6, 2 of 4", navigator.ReadCurrent());

            Assert.Equal("Garrison of Ortysia, prisoners, 0 of 150, heading, 3 of 4", navigator.MoveNext());
            screen.OtherPartyNameLbl = "Garrison of Poros";
            Assert.Equal("Garrison of Poros, prisoners, 0 of 150, heading, 3 of 4", navigator.ReadCurrent());
        }

        /// <summary>The opening names the other side, as a trade's does, and leaves out one that is nobody's: "Dismiss" there would sound like an order.</summary>
        [Fact]
        public void TheOpeningNamesTheOtherSide_WhereItIsSomebodys()
        {
            const string AndOn = "Up and down browse all rosters. Space moves one to the other side. ";
            FakePartyScreen screen = YourTroops(("Main Hero", 1));
            Assert.StartsWith("Party. " + AndOn, new ScreenInPlay(Descriptor(), screen, Log).Opening[0]);

            screen.PartyScreenLogic.LeftPartyName = new FakeTextObject("Prisoners of Poros");
            screen.OtherPartyNameLbl = "Prisoners of Poros";
            Assert.StartsWith("Party. Prisoners of Poros. " + AndOn, new ScreenInPlay(Descriptor(), screen, Log).Opening[0]);

            Beside("Garrison of Poros", screen);
            Assert.StartsWith("Party. Garrison of Poros. " + AndOn, new ScreenInPlay(Descriptor(), screen, Log).Opening[0]);
        }

        /// <summary>
        /// Round 147, the owner's choice: how many of a troop are wounded, which the screen
        /// writes behind the healthy ones, "3+2w". On a prisoners' row it never does. A hero
        /// has no number there, and the health bar in its place looks different while the hero
        /// is wounded (PartyCharacterVM.TroopNum and the PartyTroopTuple prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void ARow_SaysHowManyAreWounded()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 5), ("Gudra", 1), ("Ellea", 1));
            screen.MainPartyTroops[1].WoundedCount = 2;
            screen.MainPartyTroops[1].NumOfReadyToUpgradeTroops = 1;
            screen.MainPartyTroops[2].IsHero = true;
            screen.MainPartyTroops[2].IsHeroWounded = true;
            screen.MainPartyTroops[2].WoundedCount = 1;
            screen.MainPartyTroops[3].IsHero = true;
            screen.MainPartyPrisoners.Add(new FakePartyRow("Derthert", 1) { IsPrisoner = true, IsHero = true, IsHeroWounded = true });
            screen.AddPrisoners("Sea Raider", 2).WoundedCount = 2;
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Imperial Archer, 5, 2 wounded, 1 ready to upgrade", source.TextAt(1));
            Assert.Equal("Gudra, 1, wounded", source.TextAt(2));
            Assert.Equal("Ellea, 1", source.TextAt(3));
            Assert.Equal("Your prisoners, 3, 2 wounded: Derthert, 1, wounded", source.TextAt(4));
            Assert.Equal("Sea Raider, 2, none recruitable yet", source.TextAt(5));
        }

        // The last one of a troop takes its row away. Space then has nobody to move, where it
        // moved one of the troop that had come up into the place.
        [Fact]
        public void WhenTheLastOfATroopIsGiven_TheNextSpaceMovesNobody()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Imperial Archer", 1), ("Imperial Recruit", 21));
            FakePartyRow recruits = screen.MainPartyTroops[2];
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(1));

            Assert.True(navigator.Activate().Activated);
            ActivationResult again = navigator.Activate();

            Assert.True(again.NothingToActivate);
            Assert.Equal(21, recruits.Number);
            Assert.Equal("Imperial Recruit, 21, 3 of 3", navigator.MoveNext());
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Looter", 3));
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 2));
            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 1));
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 1));

            AssertEveryRowHasAnIdentityOfItsOwn(KnownScreens.CreatePartyRosterSource(screen, Log)!);
        }

        // One troop can stand in all four lists, and every reset of the game's makes the rows
        // anew (PartyVM.AfterReset, read from the game's code, v1.5.7): the cursor knows its
        // row by the list and the game's own id of the troop.
        [Fact]
        public void WhenTheGameMakesTheRowsAnew_TheCursorKeepsItsTroopInItsOwnList()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1), ("Looter", 3));
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 2));
            var navigator = new ListNavigator(KnownScreens.CreatePartyRosterSource(screen, Log)!);
            Assert.True(navigator.TryFocusIndex(2));
            Assert.Equal("Your prisoners, 2: Looter, 2, 3 of 3", navigator.ReadCurrent());

            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 1));
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 1));
            screen.MainPartyPrisoners.Clear();
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 2));

            Assert.Equal("Your prisoners, 2: Looter, 2, 5 of 5", navigator.ReadCurrent());
        }

        [Fact]
        public void TroopRowNamesItsSingleUpgradeTarget()
        {
            var screen = new FakePartyScreen();
            var row = new FakePartyRow("Imperial Recruit", 21) { NumOfReadyToUpgradeTroops = 8 };
            row.Upgrades.Add(new FakeUpgradeTarget("Imperial Infantryman"));
            screen.MainPartyTroops.Add(row);

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal(
                "Your troops, 21: Imperial Recruit, 21, 8 ready to upgrade to Imperial Infantryman",
                source.TextAt(0));
        }

        /// <summary>
        /// Round 95: each roster's first row names the roster, and is where the heading
        /// key stops; the rows read as they always did.
        /// </summary>
        [Fact]
        public void EachRostersFirstRowIsAStopForTheHeadingKey()
        {
            var screen = new FakePartyScreen();
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 4));
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Sea Raider", 2));
            screen.MainPartyTroops.Add(new FakePartyRow("Imperial Recruit", 21));

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(0));
            Assert.Equal(RowMarks.None, source.MarksAt!(1));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(2));
            Assert.StartsWith("Your troops, 21: Imperial Recruit", source.TextAt(2));
        }

        [Fact]
        public void TroopRowNamesBothUpgradePaths()
        {
            var screen = new FakePartyScreen();
            var row = new FakePartyRow("Imperial Infantryman", 7) { NumOfReadyToUpgradeTroops = 7 };
            row.Upgrades.Add(new FakeUpgradeTarget("Imperial Trained Infantryman"));
            row.Upgrades.Add(new FakeUpgradeTarget("Imperial Archer"));
            screen.MainPartyTroops.Add(row);

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal(
                "Your troops, 7: Imperial Infantryman, 7, "
                + "7 ready to upgrade to Imperial Trained Infantryman or Imperial Archer",
                source.TextAt(0));
        }

        /// <summary>A row asked for past the end of the rosters, or before their start, has a name of the mod's own.</summary>
        [Fact]
        public void ARowPastTheEnd_ReadsAsAnUnnamedItem()
        {
            var screen = new FakePartyScreen();
            screen.MainPartyTroops.Add(new FakePartyRow("Imperial Recruit", 21));

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }

        [Fact]
        public void PrisonerRowSpeaksTheReadinessCounter()
        {
            var screen = new FakePartyScreen();
            screen.AddPrisoners("Bushwacker", 5, ready: 3);

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Your prisoners, 5: Bushwacker, 5, 3 recruitable now", source.TextAt(0));
        }

        [Fact]
        public void PrisonerRowSaysNoneRecruitableYet()
        {
            var screen = new FakePartyScreen();
            screen.AddPrisoners("Freebooter", 2);

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Your prisoners, 2: Freebooter, 2, none recruitable yet", source.TextAt(0));
        }

        /// <summary>
        /// Round 164: nobody recruits a prisoner of the other side's, and the screen draws no such
        /// mark on their rows (PartyTroopTupleLeft.xml, read from the game's files, v1.5.7). The mod
        /// said "none recruitable yet" on every one of them, 694 after a battle, and the number of
        /// yours that are ready where you hold some of the same troop.
        /// </summary>
        [Fact]
        public void APrisonerOnTheOtherSide_SaysNothingOfRecruiting_AndUSaysWhatToDoFirst()
        {
            var screen = new FakePartyScreen();
            FakePartyRow raiders = screen.AddTheirPrisoners("Sea Raider", 4, readyOnYourSide: 2);
            screen.AddTheirPrisoners("Freebooter", 2);
            screen.AddPrisoners("Sea Raider", 3, ready: 2);
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Dismiss, prisoners, 6: Sea Raider, 4", source.TextAt(0));
            Assert.Equal("Freebooter, 2", source.TextAt(1));
            Assert.Equal("Your prisoners, 3: Sea Raider, 3, 2 recruitable now", source.TextAt(2));

            Assert.Equal("Move them to your side first.", source.AlternateAt!(0));
            Assert.Equal(0, raiders.Recruited);
        }

        /// <summary>Space moves one of the focused stack to the other side, through the row's own transfer.</summary>
        [Fact]
        public void SpaceTransfersOneOfAStackTheGameLetsMove()
        {
            var screen = new FakePartyScreen();
            var recruits = new FakePartyRow("Imperial Recruit", 21);
            screen.MainPartyTroops.Add(recruits);

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Null(source.ActivationRefusalAt!(0));
            new ListNavigator(source).Activate(0);
            Assert.Equal(1, recruits.Transferred);
        }

        /// <summary>
        /// The screen shows no transfer arrow on a row the game will not move, such as the main
        /// hero's (round 119: Space there was silent). Space says so, and nothing is run.
        /// </summary>
        [Fact]
        public void SpaceOnARowWithoutATransferArrowSaysNoActionHere()
        {
            var screen = new FakePartyScreen();
            var hero = new FakePartyRow("Main Hero", 1) { IsTroopTransferrable = false };
            screen.MainPartyTroops.Add(hero);
            screen.MainPartyTroops.Add(new FakePartyRow("Imperial Recruit", 21));

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(0));
            Assert.Null(source.ActivationRefusalAt!(1));
            Assert.Equal(0, hero.Transferred);
        }

        /// <summary>Recruiting too says how many went, and Shift and Ctrl hold for it as they do for a transfer.</summary>
        [Fact]
        public void URecruitsThePrisonersWhoAreReady_AndSaysHowMany()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = screen.AddPrisoners("Bushwacker", 5, ready: 3);
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Recruited one Bushwacker.", source.AlternateAt!(0));
            Assert.Equal(4, row.Number);

            screen.AtOnce = 5;
            Assert.Equal("Recruited 3 Bushwacker.", source.AlternateAt!(0));
            Assert.Equal(1, row.Number);
        }

        [Fact]
        public void URefusesHonestlyWhenNoPrisonerIsReady()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = screen.AddPrisoners("Freebooter", 2);

            Assert.Equal("None recruitable yet.", KnownScreens.CreatePartyRosterSource(screen, Log)!.AlternateAt!(0));
            Assert.Equal(0, row.Recruited);
        }

        /// <summary>
        /// The row of a troop leaves with its last one, and the game does not lower its number
        /// first. Who went is counted in the list, so the last ones are counted as well.
        /// </summary>
        [Fact]
        public void UUpgradesAlongTheSinglePath_AndCountsTheLastOnesToo()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman");
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Upgraded one.", source.AlternateAt!(0));
            Assert.Equal(7, row.Number);

            screen.AtOnce = 100;
            row.NumOfReadyToUpgradeTroops = 7;
            Assert.Equal("Upgraded 7.", source.AlternateAt!(0));
            Assert.Empty(screen.MainPartyTroops);
        }

        [Fact]
        public void PeriodReadsWhatEachPathCosts_ASentenceEach()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman", "Imperial Archer");
            row.Upgrades[0].Hint = new FakeBasicTooltip(() => "Required gold: 25.");
            row.Upgrades[1].Hint = new FakeBasicTooltip(() => "Ready?");

            var play = new ScreenInPlay(Descriptor(), screen, Log);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Path 1: Required gold: 25. Path 2: Ready?" }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// Round 164: the first row of a list says the list's heading as well, and over that the
        /// screen shows what the limit is made of (PartyScreen.xml, v1.5.7). It comes behind what
        /// the row's own troop has to tell. The rows after the first say no heading.
        /// </summary>
        [Fact]
        public void PeriodOnAListsFirstRow_ReadsTheTroop_ThenWhatTheLimitIsMadeOf()
        {
            var screen = new FakePartyScreen
            {
                MainPartyTroopSizeLimitHint = new FakeBasicTooltip(() => new List<object>
                {
                    new FakeTooltipRow("Party Troop Size Limit", string.Empty, title: true),
                    new FakeTooltipRow("Base size", "+20"),
                    new FakeTooltipRow("Clan Tier Bonus", "+30"),
                    new FakeTooltipRow(string.Empty, string.Empty),
                    new FakeTooltipRow("Total", "+50"),
                }),
            };
            FakePartyRow recruits = TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman");
            recruits.Upgrades[0].Hint = new FakeBasicTooltip(() => "Required gold: 25");
            screen.MainPartyTroops.Add(new FakePartyRow("Looter", 3) { Screen = screen });

            var play = new ScreenInPlay(Descriptor(), screen, Log);
            play.SaidAt(Key.Down);
            Assert.Equal(
                new[] { "Path 1: Required gold: 25. Party Troop Size Limit. Base size: +20. Clan Tier Bonus: +30. Total: +50" },
                play.SaidAt(Key.Period));
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// Each of the four lists has a tooltip of its own. A list with nobody in it is its
        /// heading alone while it has room, and a troop may have nothing to tell itself: Period
        /// said "No details." on both (round 164).
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void PeriodOnEachListsHeading_ReadsWhatItsOwnLimitIsMadeOf(bool withSomebodyInIt)
        {
            FakePartyScreen screen = Beside("Garrison of Poros", new FakePartyScreen
            {
                OtherPartyTroopSizeLimitHint = new FakeBasicTooltip(() => "Their troops' limit"),
                OtherPartyPrisonerSizeLimitHint = new FakeBasicTooltip(() => "Their prisoners' limit"),
                MainPartyTroopSizeLimitHint = new FakeBasicTooltip(() => "Your troops' limit"),
                MainPartyPrisonerSizeLimitHint = new FakeBasicTooltip(() => "Your prisoners' limit"),
            });
            FakePartyLogic logic = screen.PartyScreenLogic;
            logic.LeftPartyMembersSizeLimit = logic.LeftPartyPrisonersSizeLimit = 20;
            logic.RightPartyMembersSizeLimit = logic.RightPartyPrisonersSizeLimit = 60;
            if (withSomebodyInIt)
            {
                foreach (List<FakePartyRow> list in new[]
                    { screen.OtherPartyTroops, screen.OtherPartyPrisoners, screen.MainPartyTroops, screen.MainPartyPrisoners })
                {
                    list.Add(new FakePartyRow("Looter", 3) { Screen = screen });
                }
            }

            var play = new ScreenInPlay(Descriptor(), screen, Log);
            foreach (string limit in new[] { "Their troops' limit", "Their prisoners' limit", "Your troops' limit", "Your prisoners' limit" })
            {
                play.SaidAt(Key.Down);
                Assert.Equal(new[] { limit }, play.SaidAt(Key.Period));
            }
        }

        /// <summary>
        /// Round 147: a path can be open while the gold or the horse for it is missing. The
        /// game's button then does nothing, and the mod said "Upgraded one." all the same. Now
        /// the button's own tooltip says why (UpgradeTargetVM.ExecuteUpgrade, v1.5.7).
        /// </summary>
        [Fact]
        public void AnUpgradeThatCannotBePaid_SaysTheGamesReason()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman");
            row.Upgrades[0].IsInsufficient = true;
            row.Upgrades[0].Hint = new FakeBasicTooltip(() => "Required gold: 25");
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Required gold: 25", source.AlternateAt!(0));

            row.Upgrades[0].IsInsufficient = false;
            row.Upgrades[0].IsAvailable = false;
            row.Upgrades[0].Hint = null;
            Assert.Equal("This upgrade is not available.", source.AlternateAt!(0));
            Assert.Equal(0, row.Upgrades[0].Upgraded);
        }

        /// <summary>A troop of yours that can be upgraded, every one of them, along these paths.</summary>
        private static FakePartyRow TroopWithPaths(FakePartyScreen screen, string name, int number, params string[] paths)
        {
            var row = new FakePartyRow(name, number) { NumOfReadyToUpgradeTroops = number, Screen = screen };
            row.Upgrades.AddRange(paths.Select(path => new FakeUpgradeTarget(path) { Of = row }));
            screen.MainPartyTroops.Add(row);
            return row;
        }

        // Round 63, user design: Left/Right PREVIEW the paths without buying; U
        // commits to the previewed one. The old immediate upgrade made comparing
        // paths impossible.
        [Fact]
        public void LeftRightPreviewPathsWithoutUpgrading_AndUCommitsToThePreview()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");
            FakeUpgradeTarget first = row.Upgrades[0];
            FakeUpgradeTarget second = row.Upgrades[1];
            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Path 1 of 2: Imperial Trained Infantryman", source.AdjustAt!(0, +1));
            Assert.Equal(0, first.Upgraded);

            Assert.Equal("Path 2 of 2: Imperial Archer", source.AdjustAt!(0, +1));
            Assert.Equal(0, second.Upgraded);

            Assert.Equal("Upgraded one to Imperial Archer.", source.AlternateAt!(0));
            Assert.Equal(1, second.Upgraded);
            Assert.Equal(0, first.Upgraded);

            screen.AtOnce = 5;
            Assert.Equal("Upgraded 5 to Imperial Archer.", source.AlternateAt!(0));
        }

        /// <summary>
        /// Round 160, the owner's word: a path counts through several presses of U, while the
        /// cursor stays on its row. A player who comes back to the troop later may not remember
        /// which one they heard, so U asks to choose anew, and Ctrl plus Period opens the troop's
        /// own page again.
        /// </summary>
        [Fact]
        public void APathCounts_UntilTheCursorLeavesItsRow()
        {
            var screen = new FakePartyScreen();
            FakePartyRow infantry = TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");
            TroopWithPaths(screen, "Imperial Recruit", 8, "Imperial Infantryman");
            var play = new ScreenInPlay(Descriptor(), screen, Log);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Page of Imperial Infantryman" }, play.SaidAt(Key.Period, Key.LeftControl));

            Assert.Equal(new[] { "Path 2 of 2: Imperial Archer" }, play.SaidAt(Key.Left));
            Assert.Equal(new[] { "Page of Imperial Archer" }, play.SaidAt(Key.Period, Key.LeftControl));
            Assert.Equal(new[] { "Upgraded one to Imperial Archer." }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Upgraded one to Imperial Archer." }, play.SaidAt(Key.U));

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Up);
            Assert.Equal(new[] { ToChoose }, play.SaidAt(Key.U));
            Assert.Equal(new[] { "Page of Imperial Infantryman" }, play.SaidAt(Key.Period, Key.LeftControl));
            Assert.Equal(new[] { "Path 1 of 2: Imperial Trained Infantryman" }, play.SaidAt(Key.Right));
            Assert.Equal(2, infantry.Upgrades[1].Upgraded);
            Assert.Equal(0, infantry.Upgrades[0].Upgraded);
        }

        /// <summary>The list holds this by itself, whoever asks it: what was heard last counts, and on its own row alone.</summary>
        [Fact]
        public void WhatWasHeardOnOneRow_IsNoChoiceOnAnother()
        {
            var screen = new FakePartyScreen();
            FakePartyRow infantry = TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");
            FakePartyRow recruits = TroopWithPaths(screen, "Vlandian Recruit", 8, "Vlandian Footman", "Vlandian Levy Crossbowman");
            screen.AddCapturedLord("dey Meroc");
            ListSource source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Path 2 of 2: Imperial Archer", source.AdjustAt!(0, -1));
            Assert.Equal(ToChoose, source.AlternateAt!(1));
            Assert.Equal("Path 1 of 2: Vlandian Footman", source.AdjustAt!(1, +1));
            Assert.Equal(ToChoose, source.AlternateAt!(0));

            Assert.Equal("Path 1 of 2: Imperial Trained Infantryman", source.AdjustAt!(0, +1));
            Assert.Equal("Talk, 1 of 2", source.AdjustAt!(2, +1));
            Assert.Equal(ToChoose, source.AlternateAt!(0));
            Assert.All(infantry.Upgrades.Concat(recruits.Upgrades), path => Assert.Equal(0, path.Upgraded));
        }

        /// <summary>The paths go round at both ends, and Left begins at the last one.</summary>
        [Fact]
        public void LeftAndRight_GoRoundTheUpgradePaths()
        {
            var screen = new FakePartyScreen();
            TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");
            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Path 2 of 2: Imperial Archer", source.AdjustAt!(0, -1));
            Assert.Equal("Path 1 of 2: Imperial Trained Infantryman", source.AdjustAt!(0, +1));
            Assert.Equal("Path 2 of 2: Imperial Archer", source.AdjustAt!(0, -1));
            Assert.Equal("Path 1 of 2: Imperial Trained Infantryman", source.AdjustAt!(0, -1));
        }

        [Fact]
        public void UOnAMultiPathTroopWithoutAPreview_GuidesInsteadOfGuessing()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");

            Assert.Equal(ToChoose, KnownScreens.CreatePartyRosterSource(screen, Log)!.AlternateAt!(0));
            Assert.Equal(0, row.Upgrades[0].Upgraded);
        }

        [Fact]
        public void UOnATroopWithNowhereToGo_SaysSo()
        {
            FakePartyScreen screen = YourTroops(("Main Hero", 1));

            Assert.Equal("No upgrades for this troop.", KnownScreens.CreatePartyRosterSource(screen, Log)!.AlternateAt!(0));
        }
    }
}
