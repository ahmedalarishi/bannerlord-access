using System.Collections.Generic;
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
            }

            public string Name { get; }

            public int Number { get; }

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

            public void ExecuteRecruitTroop()
            {
                // Mirrors the real VM: self-guarded on the game's readiness flag.
                if (IsTroopRecruitable)
                {
                    Recruited++;
                }
            }

            public void ExecuteTransferSingle() => Transferred++;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")]
        private sealed class FakePartyScreen
        {
            public List<FakePartyRow> OtherPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> OtherPartyPrisoners { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyTroops { get; } = new List<FakePartyRow>();

            public List<FakePartyRow> MainPartyPrisoners { get; } = new List<FakePartyRow>();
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
