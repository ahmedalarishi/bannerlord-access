using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The party screen's two popups, which list everybody who can be upgraded and every prisoner
    /// who can be recruited (round 165). Two buttons over your side open them, for the mouse alone.
    /// The owner chose a row for each button, at the head of your troops. What each popup shows and
    /// when the game tells of it is read from the game's code and its prefabs, v1.5.7.
    /// </summary>
    public class PartyPopupsTests : ScreenBuilderTests
    {
        private const string Coin = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";
        private const string Horse = "<img src=\"StdAssets\\ItemIcons\\Mount\" extend=\"14\">";
        private const string Morale = "<img src=\"General\\Icons\\Morale@2x\" extend=\"4\">";

        private const string UpgradesOpen =
            "Upgrade Troops. Up and down browse. Left and Right go through a troop's upgrade paths, "
            + "Space upgrades one along the path you heard. Period reads the costs, F1 what has changed. "
            + "Enter confirms, Escape cancels.";

        private const string RecruitingOpen =
            "Recruit Prisoners. Up and down browse. Space recruits one, and on the last row everybody. "
            + "F1 says what has changed. Enter confirms, Escape cancels.";

        private const string WhichPath =
            "This troop has 2 upgrade paths. Left and Right preview them, then U upgrades along the previewed path.";

        private readonly FakePartyScreen _screen = new FakePartyScreen();
        private readonly FakePartyRow _recruits;
        private readonly FakePartyRow _horsemen;

        /// <summary>A party with two kinds of troops that can go on, and three kinds of prisoners, two of them ready.</summary>
        public PartyPopupsTests()
        {
            _screen.OtherPartyTroops.Add(new FakePartyRow("Deserter", 2) { Screen = _screen });
            _screen.MainPartyTroops.Add(new FakePartyRow("Main Hero", 1) { Screen = _screen });
            _recruits = Troop("Imperial Recruit", 14, ready: 3, "Imperial Infantryman", "Imperial Archer");
            _horsemen = Troop("Imperial Heavy Horseman", 5, ready: 2, "Imperial Cataphract");
            _screen.AddPrisoners("Looter", 8, ready: 3);
            _screen.AddPrisoners("Mountain Bandit", 6);
            _screen.AddPrisoners("Sea Raider", 4, ready: 2);
            _screen.CountAnew();
        }

        private FakePartyRow Troop(string name, int number, int ready, params string[] paths)
        {
            var row = new FakePartyRow(name, number) { NumOfReadyToUpgradeTroops = ready, Screen = _screen };
            row.Upgrades.AddRange(paths.Select(path => new FakeUpgradeTarget(path)
            {
                Of = row, Hint = new FakeBasicTooltip(() => $"Upgrade to {path}\nCost: 25"),
            }));
            _screen.MainPartyTroops.Add(row);
            return row;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")!;
        }

        private ListSource Party() => KnownScreens.CreatePartyRosterSource(_screen, Log);

        /// <summary>The rows of a popup as the game has it now.</summary>
        private ListSource Popup(FakePartyPopup popup)
        {
            ScreenDescriptor descriptor = Descriptor().AutoPopups!
                .Single(entry => ReferenceEquals(_screen.GetType().GetProperty(entry.PopupProperty)!.GetValue(_screen), popup)).Descriptor;
            return descriptor.PopupListSource!(popup, _screen, Log)!;
        }

        private ScreenInPlay Play()
        {
            var play = new ScreenInPlay(Descriptor(), _screen, Log);
            _screen.Reports = play.Report;
            return play;
        }

        /// <summary>The screen with a popup up, opened by Space on its row, and what the popup said.</summary>
        private ScreenInPlay PlayIn(string button, out string[] opening)
        {
            ScreenInPlay play = Play();
            play.GoTo(button);
            opening = play.SaidAt(Key.Space);
            return play;
        }

        private ScreenInPlay PlayIn(string button) => PlayIn(button, out _);

        /// <summary>Enter, which the mod hears and the game takes as its Done.</summary>
        private static string[] SaidAtDone(ScreenInPlay play, FakePartyPopup popup) => play.Said(() =>
        {
            play.Keys.NoteEnterPressed();
            play.Keys.NoteEnterReleased();
            popup.ExecuteDone();
        });

        /// <summary>Escape, which the mod hears and the game takes as its Cancel.</summary>
        private static string[] SaidAtCancel(ScreenInPlay play, FakePartyPopup popup) => play.Said(() =>
        {
            play.Keys.NoteEscapePressed();
            popup.ExecuteCancel();
        });

        // ---- the two buttons ----

        [Fact]
        public void TheTwoButtons_StandAtTheHeadOfYourTroops_WithTheirNumbers()
        {
            Assert.Equal(
                new[]
                {
                    "Dismiss, troops, 2: Deserter, 2",
                    "Upgrade Troops, 5",
                    "Recruit Prisoners, 5",
                    "Your troops, 20: Main Hero, 1",
                },
                Spoken(Party()).Take(4));
            Assert.Equal(
                new[] { RowMarks.SectionStart, RowMarks.SectionStart, RowMarks.None, RowMarks.SectionStart },
                Marks(Party()).Take(4));
        }

        /// <summary>The screen has both buttons over your side also where it shows your prisoners alone.</summary>
        [Fact]
        public void WhereOnlyPrisonersAreHandled_TheyStandInFrontOfYourPrisoners()
        {
            _screen.AreMembersRelevantOnCurrentMode = false;
            _screen.CountAnew();

            Assert.Equal(new[] { "Upgrade Troops, 5", "Recruit Prisoners, 5", "Your prisoners, 18: Looter, 8, 3 recruitable now" }, Spoken(Party()).Take(3));
            Assert.Equal(
                "Upgrade Troops, 5, disabled: Troops are not upgradable in this screen, 1 of 5",
                Play().GoTo("Upgrade Troops"));
        }

        [Fact]
        public void AGreyButton_SaysTheGamesReason()
        {
            _screen.MainPartyTroops.Clear();
            _screen.CountAnew();
            ScreenInPlay play = Play();

            Assert.Equal("Upgrade Troops, 0, disabled: You don't have any upgradable troops, 2 of 6", play.GoTo("Upgrade Troops"));
            Assert.Equal(new[] { "Upgrade Troops, 0, disabled: You don't have any upgradable troops" }, play.SaidAt(Key.Space));
            Assert.False(_screen.UpgradePopUp.IsOpen);
        }

        [Fact]
        public void Period_ReadsWhatTheMouseShowsOverAButton()
        {
            ScreenInPlay play = Play();

            play.GoTo("Upgrade Troops");
            Assert.Equal(new[] { "Some of your troops are ready to upgrade." }, play.SaidAt(Key.Period));
            play.GoTo("Recruit Prisoners");
            Assert.Equal(new[] { "Some of your prisoners are recruitable." }, play.SaidAt(Key.Period));
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            AssertEveryRowHasAnIdentityOfItsOwn(Party());

            _screen.ExecuteOpenUpgradePopUp();
            AssertEveryRowHasAnIdentityOfItsOwn(Popup(_screen.UpgradePopUp));
            _screen.UpgradePopUp.ExecuteDone();

            _screen.ExecuteOpenRecruitPopUp();
            AssertEveryRowHasAnIdentityOfItsOwn(Popup(_screen.RecruitPopUp));
        }

        // ---- the troops who can be upgraded ----

        /// <summary>The game tells that the popup is open before it has filled its list, and the first arrow finds it filled.</summary>
        [Fact]
        public void SpaceOnTheFirstButton_OpensItsPopup_WhichSaysWhatItIs()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops", out string[] opening);

            Assert.Equal(new[] { UpgradesOpen }, opening);
            Assert.Equal(
                new[] { "Imperial Recruit, 3 of 14 ready, 25 Denars, to Imperial Infantryman or Imperial Archer, 1 of 2" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Imperial Heavy Horseman, 2 of 5 ready, 25 Denars, to Imperial Cataphract, 2 of 2" }, play.SaidAt(Key.Down));
        }

        /// <summary>The price is red on the screen where the gold for one of them is missing.</summary>
        [Fact]
        public void APriceYouCannotPay_SaysSo()
        {
            _recruits.HasEnoughGold = false;
            _recruits.Upgrades.ForEach(path => path.IsInsufficient = true);
            _screen.ExecuteOpenUpgradePopUp();

            Assert.Equal(
                new[]
                {
                    "Imperial Heavy Horseman, 2 of 5 ready, 25 Denars, to Imperial Cataphract",
                    "Imperial Recruit, 3 of 14 ready, 25 Denars, not enough, to Imperial Infantryman or Imperial Archer",
                },
                Spoken(Popup(_screen.UpgradePopUp)));
        }

        /// <summary>
        /// The screen has a picture under a path's button for the horse that it uses up, and one for
        /// the perk that a bandit's path needs. Each is red while it is missing, and the mouse shows
        /// its name.
        /// </summary>
        [Theory]
        [InlineData(true, "to Imperial Cataphract, needs War Horse")]
        [InlineData(false, "to Imperial Cataphract, War Horse missing")]
        public void APath_SaysWhichHorseItNeeds_OrThatItIsMissing(bool isThere, string said)
        {
            _horsemen.Upgrades[0].Requirements.Horse("War Horse", isThere);
            _horsemen.Upgrades[0].IsInsufficient = !isThere;
            _screen.ExecuteOpenUpgradePopUp();

            Assert.Contains("Imperial Heavy Horseman, 2 of 5 ready, 25 Denars, " + said, Spoken(Popup(_screen.UpgradePopUp)));
        }

        /// <summary>Where one of two paths needs something, the "or" does not run into it.</summary>
        [Fact]
        public void OfTwoPaths_EachSaysWhatItNeeds()
        {
            _recruits.Upgrades[0].Requirements.Perk("Veteran's Respect", isThere: false);
            _screen.ExecuteOpenUpgradePopUp();

            Assert.Contains(
                "Imperial Recruit, 3 of 14 ready, 25 Denars, to Imperial Infantryman, Veteran's Respect missing, or Imperial Archer",
                Spoken(Popup(_screen.UpgradePopUp)));
        }

        /// <summary>
        /// Left and Right say the paths, with what each needs, and buy nothing. A path whose gold is
        /// missing says that too: the price on the row is the first path's alone.
        /// </summary>
        [Fact]
        public void LeftAndRight_SayThePathsWithWhatIsMissing()
        {
            _recruits.Upgrades[0].IsAvailable = false;
            _recruits.Upgrades[1].IsInsufficient = true;
            _horsemen.Upgrades[0].Requirements.Horse("War Horse", isThere: false);
            _horsemen.Upgrades[0].IsInsufficient = true;
            ScreenInPlay play = PlayIn("Upgrade Troops");

            play.GoTo("Imperial Recruit");
            Assert.Equal(new[] { "Path 1 of 2: Imperial Infantryman, not available" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Path 2 of 2: Imperial Archer, not enough Denars" }, play.SaidAt(Key.Right));
            play.GoTo("Imperial Heavy Horseman");
            Assert.Equal(new[] { "Path 1 of 1: Imperial Cataphract, War Horse missing" }, play.SaidAt(Key.Right));
            Assert.Equal(19, _recruits.Number + _horsemen.Number);
        }

        /// <summary>On the screen's own list the paths stay as they were: its open card has no pictures of what is needed.</summary>
        [Fact]
        public void OnTheScreensOwnList_APathSaysItsNameAlone()
        {
            _horsemen.Upgrades[0].Requirements.Horse("War Horse", isThere: false);
            _horsemen.Upgrades[0].IsInsufficient = true;
            ScreenInPlay play = Play();

            Assert.Equal(
                "Imperial Heavy Horseman, 5, 2 ready to upgrade to Imperial Cataphract, 6 of 9", play.GoTo("Imperial Heavy Horseman"));
            Assert.Equal(new[] { "Path 1 of 1: Imperial Cataphract" }, play.SaidAt(Key.Right));
        }

        /// <summary>Space and U do the same here: nothing else can be done with a row. Shift takes five and Ctrl all, as the game counts.</summary>
        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.U)]
        public void SpaceAndU_UpgradeAlongThePathThatWasHeard(Key key)
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Recruit");

            Assert.Equal(new[] { WhichPath }, play.SaidAt(key));
            play.SaidAt(Key.Left);
            Assert.Equal(new[] { "Upgraded one to Imperial Archer." }, play.SaidAt(key));
            _screen.AtOnce = int.MaxValue;
            Assert.Equal(new[] { "Upgraded 2 to Imperial Archer." }, play.SaidAt(key, Key.LeftControl));
            Assert.Equal(11, _recruits.Number);
        }

        /// <summary>As on the screen's own list, by the owner's word of round 160: a path counts while the cursor stays on the troop's row.</summary>
        [Fact]
        public void AnotherRow_ForgetsThePathThatWasHeard()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Recruit");
            play.SaidAt(Key.Right);
            play.SaidAt(Key.Down);
            play.SaidAt(Key.Up);

            Assert.Equal(new[] { WhichPath }, play.SaidAt(Key.Space));
            Assert.Equal(14, _recruits.Number);
        }

        /// <summary>
        /// When nobody of a troop is ready any more it leaves the popup. The next press upgrades
        /// nobody then: the cursor waits in the gap for an arrow, and each way to press says so.
        /// </summary>
        [Theory]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.LeftControl)]
        public void WhenATroopLeavesThePopup_TheNextPressUpgradesNobody(Key held)
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Recruit");
            play.SaidAt(Key.Left);
            _screen.AtOnce = 5;
            Assert.Equal(new[] { "Upgraded 3 to Imperial Archer." }, play.SaidAt(Key.Space, held));

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space, held));
            Assert.Equal(5, _horsemen.Number);
            Assert.Equal(new[] { "Imperial Heavy Horseman, 2 of 5 ready, 25 Denars, to Imperial Cataphract, 1 of 1" }, play.SaidAt(Key.Down));
        }

        /// <summary>Period reads each path's tooltip, and Ctrl plus Period opens the page of the path heard last, else the troop's.</summary>
        [Fact]
        public void PeriodReadsTheCosts_AndCtrlPeriodOpensThePage()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Recruit");

            Assert.Equal(
                "Path 1: Upgrade to Imperial Infantryman. Cost: 25. Path 2: Upgrade to Imperial Archer. Cost: 25",
                TextSanitizer.Sanitize(Assert.Single(play.SaidAt(Key.Period))));
            Assert.Contains("Page of Imperial Recruit", string.Join(" ", play.SaidAt(Key.Period, Key.LeftControl)));
            play.SaidAt(Key.Left);
            Assert.Contains("Page of Imperial Archer", string.Join(" ", play.SaidAt(Key.Period, Key.LeftControl)));
        }

        // ---- the prisoners who can be recruited ----

        [Fact]
        public void TheSecondButton_OpensThePrisonersWhoAreReady_WithEverybodyLast()
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners", out string[] opening);

            Assert.Equal(new[] { RecruitingOpen }, opening);
            Assert.Equal(new[] { "Looter, 3 of 8 ready, -1 Morale, 1 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Sea Raider, 2 of 4 ready, -1 Morale, 2 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Recruit All, 3 of 3" }, play.SaidAt(Key.Down));
        }

        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.U)]
        public void SpaceAndU_RecruitFromARow(Key key)
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            play.GoTo("Looter");

            Assert.Equal(new[] { "Recruited one Looter." }, play.SaidAt(key));
            Assert.Equal("Looter, 2 of 7 ready, -1 Morale", Spoken(Popup(_screen.RecruitPopUp))[0]);
            _screen.AtOnce = int.MaxValue;
            Assert.Equal(new[] { "Recruited 2 Looter." }, play.SaidAt(key, Key.LeftControl));
            Assert.Equal(new[] { "Sea Raider, 2 of 4 ready, -1 Morale", "Recruit All" }, Spoken(Popup(_screen.RecruitPopUp)));
        }

        /// <summary>The game recruits from the last to the first. The answer names them as they stood in the list.</summary>
        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.U)]
        public void RecruitAll_NamesWhoCame(Key key)
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            play.SaidAt(Key.End);

            Assert.Equal(new[] { "Recruited 3 Looter, 2 Sea Raider." }, play.SaidAt(key));
            Assert.Equal(new[] { "Recruit All" }, Spoken(Popup(_screen.RecruitPopUp)));
            Assert.Equal(new[] { "Nobody is left to recruit." }, play.SaidAt(key));
        }

        /// <summary>The game says nothing of who came. Whoever it left where they were is not named.</summary>
        [Fact]
        public void RecruitAll_DoesNotNameOneWhomTheGameLeftThere()
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            play.SaidAt(Key.End);
            _screen.MainPartyPrisoners[0].IsTroopRecruitable = false;

            Assert.Equal(new[] { "Recruited 2 Sea Raider." }, play.SaidAt(Key.Space));
        }

        /// <summary>The recruit button's own tooltip never shows in this popup, and a right click on the row opens the troop's page.</summary>
        [Fact]
        public void APrisonersRow_HasAPage_AndNothingMoreToRead()
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            play.GoTo("Looter");

            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
            Assert.Contains("Page of Looter", string.Join(" ", play.SaidAt(Key.Period, Key.LeftControl)));
        }

        // ---- what has changed ----

        /// <summary>The lines at the foot of a popup count from its opening, in the screen's order, each only while it has something to say.</summary>
        [Fact]
        public void F1SaysWhatHasChangedSinceTheOpening()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            Assert.Equal(new[] { "No changes yet." }, play.SaidAt(Key.F1));

            _screen.UpgradePopUp.GoldChangeText = "-150" + Coin;
            _screen.UpgradePopUp.HorseChangeText = "-2" + Horse;
            _screen.UpgradePopUp.UsedHorsesHint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("War Horse", "2"),
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("Total", "2"),
            });

            Assert.Equal("-150 Denars. -2 Mount. War Horse: 2. Total: 2", TextSanitizer.Sanitize(Assert.Single(play.SaidAt(Key.F1))));
        }

        [Fact]
        public void F1AmongThePrisoners_SaysTheMorale()
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            _screen.RecruitPopUp.MoraleChangeText = "-3" + Morale;

            Assert.Equal("-3 Morale", TextSanitizer.Sanitize(Assert.Single(play.SaidAt(Key.F1))));
        }

        // ---- and back ----

        /// <summary>The game counts anew only after it has told that the popup is shut: the row is said with the new number.</summary>
        [Fact]
        public void AfterEnter_TheButtonsRowIsSaid_WithItsNewNumber()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Heavy Horseman");
            play.SaidAt(Key.Space);

            Assert.Equal(new[] { "Upgrade Troops, 4" }, SaidAtDone(play, _screen.UpgradePopUp));
            Assert.Equal(new[] { "Recruit Prisoners, 5, 3 of 9" }, play.SaidAt(Key.Down));
        }

        [Fact]
        public void WhenEverybodyIsRecruited_TheButtonIsGreyAfterwards()
        {
            ScreenInPlay play = PlayIn("Recruit Prisoners");
            play.SaidAt(Key.End);
            play.SaidAt(Key.Space);

            Assert.Equal(
                new[] { "Recruit Prisoners, 0, disabled: You don't have any recruitable prisoners" }, SaidAtDone(play, _screen.RecruitPopUp));
        }

        [Fact]
        public void EscapeWithNothingChanged_ClosesAtOnce()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");

            Assert.Equal(new[] { "Upgrade Troops, 5" }, SaidAtCancel(play, _screen.UpgradePopUp));
        }

        /// <summary>With something changed the game asks first, in a window of its own that speaks for itself. A yes puts everything back.</summary>
        [Fact]
        public void EscapeAfterAChange_LeavesTheOldNumber()
        {
            ScreenInPlay play = PlayIn("Upgrade Troops");
            play.GoTo("Imperial Heavy Horseman");
            play.SaidAt(Key.Space);

            Assert.Empty(SaidAtCancel(play, _screen.UpgradePopUp));
            Assert.True(_screen.UpgradePopUp.AsksWhetherToCancel);
            Assert.Equal(new[] { "Upgrade Troops, 5" }, play.Said(_screen.UpgradePopUp.SayYes));
        }
    }
}
