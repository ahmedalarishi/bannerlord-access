using System.Collections.Generic;
using System.Linq;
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

            public object? Hint { get; set; }

            [OnlyInTheFake]
            public int Upgraded { get; private set; }

            public void ExecuteUpgrade() => Upgraded++;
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
                }
            }

            public void ExecuteTransferSingle()
            {
                Transferred++;
                Screen?.MoveOne(this);
            }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")]
        private sealed class FakePartyScreen
        {
            public List<FakePartyRow> OtherPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> OtherPartyPrisoners { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyPrisoners { get; } = new List<FakePartyRow>();

            public bool IsDoneDisabled { get; set; }

            public string DoneLbl => "Done";

            public FakeHint DoneHint { get; } = new FakeHint();

            /// <summary>The screen's own two popups, for upgrading and for recruiting prisoners, close on Enter themselves.</summary>
            public bool IsAnyPopUpOpen { get; set; }

            /// <summary>
            /// As the game moves one of a troop: the other side's row gets one more, or a new row
            /// opens at the end of that list, and a row left with none goes at once (TransferTroop
            /// and ExecuteRemoveZeroCounts of PartyVM, read from the game's code, v1.5.7).
            /// </summary>
            [OnlyInTheFake]
            public void MoveOne(FakePartyRow row)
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

                there.Number++;
                row.Number--;
                from.RemoveAll(left => left.Number == 0);
            }
        }

        /// <summary>A screen with troops of yours, each "name, number", that the game can move.</summary>
        private static FakePartyScreen YourTroops(params (string Name, int Number)[] troops)
        {
            var screen = new FakePartyScreen();
            screen.MainPartyTroops.AddRange(troops.Select(troop => new FakePartyRow(troop.Name, troop.Number) { Screen = screen }));
            return screen;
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
            Assert.Equal("Your troops: Main Hero, 1, 2 of 4", navigator.MovePrevious());
            Assert.Equal("Their troops: Imperial Archer, 2, 1 of 4", navigator.MovePrevious());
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
            Assert.Equal("Your prisoners: Looter, 2, 3 of 3", navigator.ReadCurrent());

            screen.OtherPartyTroops.Add(new FakePartyRow("Looter", 1));
            screen.OtherPartyPrisoners.Add(new FakePartyRow("Looter", 1));
            screen.MainPartyPrisoners.Clear();
            screen.MainPartyPrisoners.Add(new FakePartyRow("Looter", 2));

            Assert.Equal("Your prisoners: Looter, 2, 5 of 5", navigator.ReadCurrent());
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
                "Your troops: Imperial Recruit, 21, 8 ready to upgrade to Imperial Infantryman",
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
            Assert.StartsWith("Your troops: Imperial Recruit", source.TextAt(2));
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
                "Your troops: Imperial Infantryman, 7, "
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

            Assert.Equal("Your prisoners: Bushwacker, 5, 3 recruitable now", source.TextAt(0));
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

            Assert.Equal("Your prisoners: Freebooter, 2, none recruitable yet", source.TextAt(0));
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
            source.ActivateAt(0);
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

        [Fact]
        public void AlternateActionRecruitsOneWhenReady()
        {
            var row = new FakePartyRow("Bushwacker", 5)
            {
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = true,
                NumOfRecruitablePrisoners = 3,
            };

            string? announced = KnownScreens.PartyAlternateAction(row, Log);

            Assert.Equal("Recruited one Bushwacker.", announced);
            Assert.Equal(1, row.Recruited);
        }

        [Fact]
        public void AlternateActionRefusesHonestlyWhenNoneAreReady()
        {
            var row = new FakePartyRow("Freebooter", 2)
            {
                IsRecruitablePrisoner = true,
                IsTroopRecruitable = false,
                NumOfRecruitablePrisoners = 0,
            };

            string? announced = KnownScreens.PartyAlternateAction(row, Log);

            Assert.Equal("None recruitable yet.", announced);
            Assert.Equal(0, row.Recruited);
        }

        [Fact]
        public void AlternateActionUpgradesAlongTheSinglePath()
        {
            var row = new FakePartyRow("Imperial Recruit", 21) { NumOfReadyToUpgradeTroops = 8 };
            var target = new FakeUpgradeTarget("Imperial Infantryman");
            row.Upgrades.Add(target);

            string? announced = KnownScreens.PartyAlternateAction(row, Log);

            Assert.Equal("Upgraded one.", announced);
            Assert.Equal(1, target.Upgraded);
        }

        // Round 63, user design: Left/Right PREVIEW the paths without buying; U
        // commits to the previewed one. The old immediate upgrade made comparing
        // paths impossible.
        [Fact]
        public void LeftRightPreviewPathsWithoutUpgrading_AndUCommitsToThePreview()
        {
            var screen = new FakePartyScreen();
            var row = new FakePartyRow("Imperial Infantryman", 7) { NumOfReadyToUpgradeTroops = 7 };
            var first = new FakeUpgradeTarget("Imperial Trained Infantryman");
            var second = new FakeUpgradeTarget("Imperial Archer");
            row.Upgrades.Add(first);
            row.Upgrades.Add(second);
            screen.MainPartyTroops.Add(row);
            var source = KnownScreens.CreatePartyRosterSource(screen, Log)!;

            Assert.Equal("Path 1 of 2: Imperial Trained Infantryman", source.AdjustAt!(0, +1));
            Assert.Equal(0, first.Upgraded);

            Assert.Equal("Path 2 of 2: Imperial Archer", source.AdjustAt!(0, +1));
            Assert.Equal(0, second.Upgraded);

            Assert.Equal("Upgraded one to Imperial Archer.", KnownScreens.PartyAlternateAction(row, Log));
            Assert.Equal(1, second.Upgraded);
            Assert.Equal(0, first.Upgraded);
        }

        [Fact]
        public void UOnAMultiPathTroopWithoutAPreview_GuidesInsteadOfGuessing()
        {
            var row = new FakePartyRow("Imperial Infantryman", 7) { NumOfReadyToUpgradeTroops = 7 };
            var first = new FakeUpgradeTarget("Imperial Trained Infantryman");
            row.Upgrades.Add(first);
            row.Upgrades.Add(new FakeUpgradeTarget("Imperial Archer"));

            string? announced = KnownScreens.PartyAlternateAction(row, Log);

            Assert.Equal(
                "This troop has 2 upgrade paths. "
                + "Left and Right preview them, then U upgrades along the previewed path.",
                announced);
            Assert.Equal(0, first.Upgraded);
        }
    }
}
