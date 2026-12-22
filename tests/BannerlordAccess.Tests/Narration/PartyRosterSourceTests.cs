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
        /// <summary>A troop as the game's CharacterObject: its name is the game's own kind of text.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.CharacterObject")]
        private sealed class FakeCharacter
        {
            public FakeCharacter(string name)
            {
                Name = new FakeTextObject(name);
            }

            public FakeTextObject Name { get; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.UpgradeTargetVM")]
        private sealed class FakeUpgradeTarget
        {
#pragma warning disable IDE0052 // read via the reflection field fallback, like the game's private field
            private readonly FakeCharacter _upgradeTarget;
#pragma warning restore IDE0052

            public FakeUpgradeTarget(string targetName)
            {
                _upgradeTarget = new FakeCharacter(targetName);
            }

            public bool IsAvailable { get; set; } = true;

            /// <summary>The gold or the horse for it is missing, though the troop has the experience.</summary>
            public bool IsInsufficient { get; set; }

            public object? Hint { get; set; }

            /// <summary>The row the path belongs to, which loses those that go along it.</summary>
            [OnlyInTheFake]
            public FakePartyRow? Of { get; set; }

            [OnlyInTheFake]
            public int Upgraded { get; private set; }

            /// <summary>As the game's: without the experience, the gold or the horse a press does nothing, and says nothing.</summary>
            public void ExecuteUpgrade()
            {
                if (IsAvailable && !IsInsufficient)
                {
                    Upgraded++;
                    Of?.Screen?.TakeOut(Of, Of.NumOfReadyToUpgradeTroops);
                }
            }
        }

        /// <summary>
        /// A row of the party screen, as the game's PartyCharacterVM. Its transfer arrow shows
        /// only while IsTroopTransferrable is set (the PartyTroopTuple prefab, game version
        /// 1.5.7): not on the main hero's row.
        /// </summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyCharacterVM")]
        private sealed class FakePartyRow
        {
            public FakePartyRow(string name, int number)
            {
                Name = name;
                Number = number;
                StringId = name.ToLowerInvariant().Replace(' ', '_');
            }

            public string Name { get; }

            /// <summary>The game's own id of the troop, of which a list has one row (PartyCharacterVM.StringId).</summary>
            public string StringId { get; }

            public int Number { get; set; }

            public int WoundedCount { get; set; }

            /// <summary>The lock the player has put on the row: the keys that move everybody leave it where it is.</summary>
            public bool IsLocked { get; set; }

            public bool IsHero { get; set; }

            public bool IsHeroWounded { get; set; }

            public bool IsPrisoner { get; set; }

            public int NumOfReadyToUpgradeTroops { get; set; }

            public bool IsRecruitablePrisoner { get; set; }

            public bool IsTroopRecruitable { get; set; }

            public int NumOfRecruitablePrisoners { get; set; }

            public List<FakeUpgradeTarget> Upgrades { get; } = new List<FakeUpgradeTarget>();

            public bool IsTroopTransferrable { get; set; } = true;

            [OnlyInTheFake]
            public int Recruited { get; private set; }

            [OnlyInTheFake]
            public int Transferred { get; private set; }

            /// <summary>The screen between whose lists the troop moves; without it a transfer is only counted.</summary>
            [OnlyInTheFake]
            public FakePartyScreen? Screen { get; set; }

            public void ExecuteRecruitTroop()
            {
                // Mirrors the real VM: self-guarded on the game's readiness flag.
                if (IsTroopRecruitable)
                {
                    Recruited++;
                    Screen?.TakeOut(this, NumOfRecruitablePrisoners);
                }
            }

            public void ExecuteTransferSingle()
            {
                Transferred++;
                Screen?.Move(this);
            }
        }

        /// <summary>The room in each list; none said where it is zero. And whose the other side is.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.Party.PartyScreenLogic")]
        private sealed class FakePartyLogic
        {
            /// <summary>The party on the other side; none where the screen was opened without one.</summary>
            public object? LeftOwnerParty { get; set; }

            /// <summary>What the opener of the screen calls the other side; empty or none where it says nothing.</summary>
            public FakeTextObject? LeftPartyName { get; set; }

            public int LeftPartyMembersSizeLimit { get; set; }

            public int LeftPartyPrisonersSizeLimit { get; set; }

            public int RightPartyMembersSizeLimit { get; set; }

            public int RightPartyPrisonersSizeLimit { get; set; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")]
        private sealed class FakePartyScreen
        {
            public FakePartyLogic PartyScreenLogic { get; } = new FakePartyLogic();

            /// <summary>
            /// What the screen writes over the other side: the party's name, or else what the
            /// opener calls it, or else "Dismiss" (PartyVM.InitializeStaticInformation, read
            /// from the game's code, v1.5.7).
            /// </summary>
            public string OtherPartyNameLbl { get; set; } = "Dismiss";

            public string TroopsLabel { get; set; } = "Troops";

            public string PrisonersLabel { get; set; } = "Prisoners";

            /// <summary>Whether the screen shows the lists of troops now: not where only prisoners are handled.</summary>
            public bool AreMembersRelevantOnCurrentMode { get; set; } = true;

            /// <summary>Whether the screen shows the lists of prisoners now: not where only troops are handled.</summary>
            public bool ArePrisonersRelevantOnCurrentMode { get; set; } = true;

            public List<FakePartyRow> OtherPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> OtherPartyPrisoners { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyPrisoners { get; } = new List<FakePartyRow>();

            public bool IsDoneDisabled { get; set; }

            public string DoneLbl => "Done";

            public FakeHint DoneHint { get; } = new FakeHint();

            /// <summary>The screen's own two popups, for upgrading and for recruiting prisoners, close on Enter themselves.</summary>
            public bool IsAnyPopUpOpen { get; set; }

            /// <summary>How many go at one press: the game takes five while Shift is held, and all of them while Ctrl is.</summary>
            [OnlyInTheFake]
            public int AtOnce { get; set; } = 1;

            /// <summary>
            /// As the game upgrades or recruits some of a troop: the row has fewer then, and the
            /// last ones take it out of its list, with its old number still on it
            /// (PartyVM.UpgradeTroop and RecruitTroop, read from the game's code, v1.5.7).
            /// </summary>
            [OnlyInTheFake]
            public void TakeOut(FakePartyRow row, int ready)
            {
                int going = Math.Min(AtOnce, ready);
                if (going < row.Number)
                {
                    row.Number -= going;
                    return;
                }

                MainPartyTroops.Remove(row);
                MainPartyPrisoners.Remove(row);
            }

            /// <summary>
            /// As the game moves some of a troop: the other side's row gets as many more, or a new
            /// row opens at the end of that list, and a row left with none goes at once (TransferTroop
            /// and ExecuteRemoveZeroCounts of PartyVM, read from the game's code, v1.5.7).
            /// </summary>
            [OnlyInTheFake]
            public void Move(FakePartyRow row) => Move(row, AtOnce);

            private void Move(FakePartyRow row, int most)
            {
                (List<FakePartyRow> from, List<FakePartyRow> to) = new[]
                {
                    (OtherPartyTroops, MainPartyTroops),
                    (MainPartyTroops, OtherPartyTroops),
                    (OtherPartyPrisoners, MainPartyPrisoners),
                    (MainPartyPrisoners, OtherPartyPrisoners),
                }.Single(way => way.Item1.Contains(row));
                FakePartyRow? there = to.Find(other => other.StringId == row.StringId);
                if (there == null)
                {
                    there = new FakePartyRow(row.Name, 0) { Screen = this };
                    to.Add(there);
                }

                int going = Math.Min(most, row.Number);
                there.Number += going;
                row.Number -= going;
                from.RemoveAll(left => left.Number == 0);
            }

            // The screen's four buttons that move everybody, and Q, E, A and D.
            public void ExecuteTransferAllOtherTroops() =>
                MoveAll(OtherPartyTroops, MainPartyTroops, PartyScreenLogic.RightPartyMembersSizeLimit);

            public void ExecuteTransferAllMainTroops() =>
                MoveAll(MainPartyTroops, OtherPartyTroops, PartyScreenLogic.LeftPartyMembersSizeLimit);

            public void ExecuteTransferAllOtherPrisoners() =>
                MoveAll(OtherPartyPrisoners, MainPartyPrisoners, PartyScreenLogic.RightPartyPrisonersSizeLimit);

            public void ExecuteTransferAllMainPrisoners() =>
                MoveAll(MainPartyPrisoners, OtherPartyPrisoners, PartyScreenLogic.LeftPartyPrisonersSizeLimit);

            /// <summary>
            /// As the game moves everybody: those that may go and are not locked, as many as the
            /// other side has room for, and all of them where it has no room left or no limit
            /// (PartyScreenLogic.TransferAllTroops, read from the game's code, v1.5.7).
            /// </summary>
            private void MoveAll(List<FakePartyRow> from, List<FakePartyRow> to, int limit)
            {
                int room = limit - to.Sum(row => row.Number);
                if (room <= 0)
                {
                    room = from.Sum(row => row.Number);
                }

                foreach (FakePartyRow row in from.Where(row => row.IsTroopTransferrable && !row.IsLocked).ToList())
                {
                    int going = Math.Min(room, row.Number);
                    Move(row, going);
                    room -= going;
                }
            }
        }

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
            screen.MainPartyPrisoners.Add(
                new FakePartyRow("Sea Raider", 2) { IsPrisoner = true, WoundedCount = 2, IsRecruitablePrisoner = true });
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
            screen.MainPartyPrisoners.Add(new FakePartyRow("Bushwacker", 5)
            {
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = true,
                NumOfRecruitablePrisoners = 3,
            });

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Your prisoners, 5: Bushwacker, 5, 3 recruitable now", source.TextAt(0));
        }

        [Fact]
        public void PrisonerRowSaysNoneRecruitableYet()
        {
            var screen = new FakePartyScreen();
            screen.MainPartyPrisoners.Add(new FakePartyRow("Freebooter", 2)
            {
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = false,
                NumOfRecruitablePrisoners = 0,
            });

            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Your prisoners, 2: Freebooter, 2, none recruitable yet", source.TextAt(0));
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
            var row = new FakePartyRow("Bushwacker", 5)
            {
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = true,
                NumOfRecruitablePrisoners = 3,
                Screen = screen,
            };
            screen.MainPartyPrisoners.Add(row);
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
            var row = new FakePartyRow("Freebooter", 2) { IsRecruitablePrisoner = true, Screen = screen };
            screen.MainPartyPrisoners.Add(row);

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

            Assert.Equal("Path 1: Required gold: 25. Path 2: Ready?", PartyUpgrades.Costs(row, Log));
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

        [Fact]
        public void UOnAMultiPathTroopWithoutAPreview_GuidesInsteadOfGuessing()
        {
            var screen = new FakePartyScreen();
            FakePartyRow row = TroopWithPaths(screen, "Imperial Infantryman", 7, "Imperial Trained Infantryman", "Imperial Archer");

            Assert.Equal(
                "This troop has 2 upgrade paths. "
                + "Left and Right preview them, then U upgrades along the previewed path.",
                KnownScreens.CreatePartyRosterSource(screen, Log)!.AlternateAt!(0));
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
