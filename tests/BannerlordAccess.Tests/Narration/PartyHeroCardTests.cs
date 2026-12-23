using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What a hero's card on the party screen offers (round 159, the owner's choice): Left and
    /// Right go through "Talk" and "Execute Prisoner", U does the one heard last, and one alone
    /// U does at once. The game's buttons act on the card that is open and not on their row, so
    /// the first tests stand over two lords: another one must never be talked to, or executed.
    /// </summary>
    public class PartyHeroCardTests : ScreenBuilderTests
    {
        private const string InAGarrison = "You can't talk to your companions while managing the garrison.";

        /// <summary>What U says where there are two, and none was heard yet.</summary>
        private const string ToChoose = "Talk or Execute Prisoner: choose with Left and Right, then U does it.";

        /// <summary>What the mouse shows over a hero's health bar, for a hero of the fake's.</summary>
        private const string HitPoints = "Hit Points: 85/105. Max. Hit Points: 105. Base: +100. Well Built: +5";

        /// <summary>What U says where it did something: a click, and no words. What comes up reads itself.</summary>
        private static readonly string[] AClickAlone = { string.Empty };

        private readonly FakePartyScreen _screen = Opened(null);

        /// <summary>As the game opens the screen: you are first in your list, and the current one.</summary>
        private static FakePartyScreen Opened(FakePartyLogic? logic)
        {
            var screen = new FakePartyScreen(logic);
            var you = new FakePartyRow("Polmarc", 1)
            {
                IsHero = true, IsTroopTransferrable = false, HeroHealthHint = FakePartyRow.HitPoints(40, 100, ("Base", "+100")), Screen = screen,
            };
            screen.MainPartyTroops.Add(you);
            screen.CurrentCharacter = you;
            return screen;
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")!;
        }

        /// <summary>The screen in play, with the cursor on a hero's row.</summary>
        private ScreenInPlay On(FakePartyRow hero)
        {
            var play = new ScreenInPlay(Descriptor(), _screen, Log);
            for (int presses = 0; presses < 20; presses++)
            {
                if (play.SaidAt(Key.Down).Single().Contains(hero.Name + ", 1"))
                {
                    return play;
                }
            }

            throw new InvalidOperationException($"No row of {hero.Name} was reached.");
        }

        // ---- the trap: another lord's card is open ----

        [Fact]
        public void U_TalksToTheLordUnderTheCursor_WhoeversCardIsOpen()
        {
            FakePartyRow other = _screen.AddCapturedLord("dey Meroc");
            FakePartyRow lord = _screen.AddCapturedLord("dey Tervagne");
            other.ExecuteSetSelected();
            ScreenInPlay play = On(lord);

            Assert.Equal(new[] { "Talk, 1 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));

            Assert.Equal(new[] { lord }, _screen.TalkedTo);
            Assert.True(lord.IsSelected);
            Assert.False(other.IsSelected);
        }

        /// <summary>
        /// The question names the row's lord, and the deed that follows it goes to whoever's card
        /// is open then. So the card has to be open before the question comes up.
        /// </summary>
        [Fact]
        public void U_AsksAboutTheLordUnderTheCursor_AndNoOtherIsExecuted()
        {
            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            FakePartyRow other = _screen.AddCapturedLord("dey Tervagne");
            other.ExecuteSetSelected();
            ScreenInPlay play = On(lord);

            Assert.Equal(new[] { "Execute Prisoner, 2 of 2" }, play.SaidAt(Key.Left));
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));
            Assert.Same(lord, _screen.AskedAbout);
            Assert.Empty(_screen.Executed);

            _screen.AnswerTheQuestionWithYes();
            Assert.Equal(new[] { lord }, _screen.Executed);
            Assert.Equal(new[] { other }, _screen.MainPartyPrisoners);

            // The row is gone, and the other lord's card is the current one now.
            Assert.Empty(play.SaidAt(Key.U));
            Assert.Empty(play.SaidAt(Key.Left));
            Assert.Empty(play.SaidAt(Key.U));
            Assert.Null(_screen.AskedAbout);
            Assert.Empty(_screen.TalkedTo);
        }

        /// <summary>A second click on the open card would close it.</summary>
        [Fact]
        public void ACardThatIsOpenAlready_StaysOpen()
        {
            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            lord.ExecuteSetSelected();
            ScreenInPlay play = On(lord);

            play.SaidAt(Key.Right);
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));

            Assert.True(lord.IsSelected);
            Assert.Equal(new[] { lord }, _screen.TalkedTo);
        }

        /// <summary>Where another card stays the open one, nothing is pressed, and the player and the log hear why.</summary>
        [Theory]
        [InlineData(Key.Right, "Talk")]
        [InlineData(Key.Left, "Execute Prisoner")]
        public void WhereTheCardDoesNotOpen_NothingIsPressed(Key arrow, string button)
        {
            FakePartyRow other = _screen.AddCapturedLord("dey Meroc");
            FakePartyRow lord = _screen.AddCapturedLord("dey Tervagne");
            other.ExecuteSetSelected();
            _screen.AnswersItsCards = false;
            ScreenInPlay play = On(lord);

            Assert.StartsWith(button, play.SaidAt(arrow).Single());
            Assert.Equal(new[] { "The card of dey Tervagne could not be opened. Nothing was done." }, play.SaidAt(Key.U));

            Assert.Empty(_screen.TalkedTo);
            Assert.Null(_screen.AskedAbout);
            string warning = Assert.Single(TakeWarnings());
            Assert.Contains($"'{button}'", warning);
            Assert.Contains("dey Tervagne", warning);
            Assert.Contains("dey Meroc", warning);
        }

        // ---- after a talk (round 164) ----

        /// <summary>
        /// The game makes the screen anew when the talk is over, with other rows over the same party.
        /// The mod began at its top, and the player had to look for the hero again.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AfterATalk_TheCursorIsBackOnTheHerosRow(bool isCaptive)
        {
            ScreenInPlay play = On(isCaptive ? _screen.AddCapturedLord("dey Meroc") : _screen.AddCompanion("Gudra"));
            play.SaidAt(Key.Right);
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));

            FakePartyScreen after = Opened(_screen.PartyScreenLogic);
            after.AddCompanion("Ellea");
            after.AddCompanion("Gudra");
            after.AddCapturedLord("dey Meroc");
            string[] said = OpensAnew(play, _screen, after);

            Assert.Equal(play.Opening.Single(), said[0]);
            Assert.Equal(new[] { isCaptive ? "Your prisoners, 1: dey Meroc, 1, 4 of 4" : "Gudra, 1, 3 of 4" }, said.Skip(1));

            // Only that once: the next time nobody left the screen for a talk.
            Assert.Equal(play.Opening, OpensAnew(play, after, Opened(_screen.PartyScreenLogic)));
        }

        /// <summary>The talk can take a hero out of the party: then the screen begins at its top, as ever.</summary>
        [Fact]
        public void AfterATalk_WithTheHeroGone_TheScreenBeginsAtItsTop()
        {
            ScreenInPlay play = On(_screen.AddCompanion("Gudra"));
            play.SaidAt(Key.U);

            Assert.Equal(play.Opening, OpensAnew(play, _screen, Opened(_screen.PartyScreenLogic)));
            Assert.Contains("Polmarc, 1, 1 of 1", play.SaidAt(Key.Down).Single());
        }

        /// <summary>
        /// A companion can open a party screen of another kind in the talk. That one begins at its
        /// top, and the one the talk began on still finds the hero's row.
        /// </summary>
        [Fact]
        public void AnotherPartyScreen_BeginsAtItsTop()
        {
            ScreenInPlay play = On(_screen.AddCompanion("Gudra"));
            play.SaidAt(Key.U);

            FakePartyScreen other = Opened(null);
            other.AddCompanion("Gudra");
            Assert.Equal(play.Opening, OpensAnew(play, _screen, other));

            FakePartyScreen after = Opened(_screen.PartyScreenLogic);
            after.AddCompanion("Gudra");
            Assert.Equal("Gudra, 1, 2 of 2", OpensAnew(play, other, after).Last());
        }

        /// <summary>A talk that did not open leaves nothing to come back from, and nor does the question before an execution.</summary>
        [Theory]
        [InlineData(Key.Right)]
        [InlineData(Key.Left)]
        public void WithoutATalk_TheScreenBeginsAtItsTop(Key arrow)
        {
            _screen.TalksFail = true;
            ScreenInPlay play = On(_screen.AddCapturedLord("dey Meroc"));
            play.SaidAt(arrow);
            play.SaidAt(Key.U);
            TakeErrors();

            FakePartyScreen after = Opened(_screen.PartyScreenLogic);
            after.AddCapturedLord("dey Meroc");

            Assert.Equal(play.Opening, OpensAnew(play, _screen, after));
        }

        /// <summary>The game takes one party screen away and puts another in its place: everything said then.</summary>
        private static string[] OpensAnew(ScreenInPlay play, FakePartyScreen before, FakePartyScreen after) => play.Said(() =>
        {
            play.Keys.OnMovieReleased(before);
            play.Keys.OnMovieLoaded("PartyScreen", after);
        });

        // ---- what the arrows go through ----

        [Fact]
        public void LeftAndRight_GoThroughWhatTheCardOffers_AndPressNothing()
        {
            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            ScreenInPlay play = On(lord);

            Assert.Equal(new[] { "Talk, 1 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Execute Prisoner, 2 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Talk, 1 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Execute Prisoner, 2 of 2" }, play.SaidAt(Key.Left));
            Assert.Equal(new[] { "Talk, 1 of 2" }, play.SaidAt(Key.Left));

            Assert.Empty(_screen.TalkedTo);
            Assert.Null(_screen.AskedAbout);
            Assert.False(lord.IsSelected);
        }

        /// <summary>The names are the game's, in the language of its texts, and one it does not give has the mod's word.</summary>
        [Fact]
        public void TheButtons_HaveTheGamesNames()
        {
            _screen.TalkLbl = "Sprechen";
            _screen.PartyScreenLogic.ExecuteWords = "Gefangenen hinrichten";
            ScreenInPlay play = On(_screen.AddCapturedLord("dey Meroc"));

            Assert.Equal(new[] { "Sprechen, 1 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Gefangenen hinrichten, 2 of 2" }, play.SaidAt(Key.Right));

            _screen.TalkLbl = string.Empty;
            Assert.Equal(new[] { "Unnamed choice, 1 of 2" }, play.SaidAt(Key.Right));
        }

        /// <summary>A button that is grey says so, with the game's reason, in the words of every grey choice.</summary>
        [Fact]
        public void AGreyButton_SaysTheGamesReason_AndIsNotPressed()
        {
            FakePartyRow companion = _screen.AddCompanion("Gudra");
            companion.NoTalkBecause = InAGarrison;
            companion.UpdateTalkable();
            ScreenInPlay play = On(companion);

            Assert.Equal(
                new[] { "Talk, disabled: You can't talk to your companions while managing the garrison, 1 of 1" },
                play.SaidAt(Key.Right));
            Assert.Equal(
                new[] { "Talk, disabled: You can't talk to your companions while managing the garrison" },
                play.SaidAt(Key.U));
            Assert.Empty(_screen.TalkedTo);

            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            lord.IsExecutable = false;
            play = On(lord);

            Assert.Equal(new[] { "Execute Prisoner, disabled: Cannot execute hero right now, 2 of 2" }, play.SaidAt(Key.Left));
            Assert.Equal(new[] { "Execute Prisoner, disabled: Cannot execute hero right now" }, play.SaidAt(Key.U));
            Assert.Null(_screen.AskedAbout);
        }

        /// <summary>
        /// The game looks anew whether you may talk to somebody as their card opens, and its
        /// button asks nobody: pressed while it is grey, it would open a talk all the same.
        /// </summary>
        [Fact]
        public void WhatTurnsGreyAsTheCardOpens_IsNotPressed()
        {
            FakePartyRow companion = _screen.AddCompanion("Gudra");
            companion.NoTalkBecause = InAGarrison;
            ScreenInPlay play = On(companion);

            Assert.Equal(new[] { "Talk, 1 of 1" }, play.SaidAt(Key.Right));
            Assert.Equal(
                new[] { "Talk, disabled: You can't talk to your companions while managing the garrison" },
                play.SaidAt(Key.U));

            Assert.Empty(_screen.TalkedTo);
        }

        // ---- what U does ----

        [Fact]
        public void ACompanionHasTalkAlone_AndUTalksAtOnce()
        {
            FakePartyRow companion = _screen.AddCompanion("Gudra");
            ScreenInPlay play = On(companion);

            Assert.Equal(AClickAlone, play.SaidAt(Key.U));

            Assert.Equal(new[] { companion }, _screen.TalkedTo);
        }

        [Fact]
        public void WithTwoAndNoneHeard_USaysHowToChoose_AndDoesNothing()
        {
            ScreenInPlay play = On(_screen.AddCapturedLord("dey Meroc"));

            Assert.Equal(new[] { ToChoose }, play.SaidAt(Key.U));

            Assert.Empty(_screen.TalkedTo);
            Assert.Null(_screen.AskedAbout);
        }

        /// <summary>The list holds this by itself, whoever asks it: what was heard on one lord's row is no choice on another's.</summary>
        [Fact]
        public void AChoice_SaysNothingAboutAnotherRow()
        {
            _screen.AddCapturedLord("dey Meroc");
            _screen.AddCapturedLord("dey Tervagne");
            ListSource source = KnownScreens.CreatePartyRosterSource(_screen, Log)!;

            Assert.Equal("Execute Prisoner, 2 of 2", source.AdjustAt!(1, -1));
            Assert.Equal(ToChoose, source.AlternateAt!(2));
            Assert.Equal("Talk, 1 of 2", source.AdjustAt!(2, +1));
            Assert.Equal(ToChoose, source.AlternateAt!(1));

            Assert.Empty(_screen.TalkedTo);
            Assert.Null(_screen.AskedAbout);
        }

        /// <summary>
        /// And it holds while the cursor stays there. A player who comes back to a row later may
        /// not remember what they chose, and one of the two is an execution.
        /// </summary>
        [Fact]
        public void AChoice_HoldsUntilTheCursorLeavesItsRow()
        {
            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            _screen.AddCapturedLord("dey Tervagne");
            ScreenInPlay play = On(lord);

            play.SaidAt(Key.Left);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { ToChoose }, play.SaidAt(Key.U));

            play.SaidAt(Key.Up);
            Assert.Equal(new[] { ToChoose }, play.SaidAt(Key.U));
            Assert.Null(_screen.AskedAbout);

            Assert.Equal(new[] { "Talk, 1 of 2" }, play.SaidAt(Key.Right));
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));
            Assert.Equal(AClickAlone, play.SaidAt(Key.U));
            Assert.Equal(new[] { lord, lord }, _screen.TalkedTo);
        }

        /// <summary>A press that the game breaks off is no success: the player hears it, and the log has the rest.</summary>
        [Fact]
        public void APressThatFails_IsSaid()
        {
            FakePartyRow companion = _screen.AddCompanion("Gudra");
            _screen.TalksFail = true;
            ScreenInPlay play = On(companion);

            Assert.Equal(new[] { "Talk did not work." }, play.SaidAt(Key.U));

            Assert.Contains("ExecuteTalk", Assert.Single(TakeErrors()));
        }

        // ---- the other keys, and the other rows ----

        /// <summary>
        /// Period says what the mouse shows over the health bar (round 164), and then over each
        /// button of the card, in the card's order. A captured lord's has one more, which recruits
        /// a prisoner: grey on every hero, so the arrows leave it out.
        /// </summary>
        [Fact]
        public void Period_ReadsWhatTheMouseShowsOverTheHealthBarAndTheButtons()
        {
            FakePartyRow companion = _screen.AddCompanion("Gudra");
            Assert.Equal(new[] { HitPoints + ". Talk" }, On(companion).SaidAt(Key.Period));

            FakePartyRow lord = _screen.AddCapturedLord("dey Meroc");
            Assert.Equal(
                new[] { HitPoints + ". Talk. Cannot recruit prisoner heroes. Execute Prisoner" }, On(lord).SaidAt(Key.Period));

            lord.IsExecutable = false;
            Assert.Equal(
                new[] { HitPoints + ". Talk. Cannot recruit prisoner heroes. Cannot execute hero right now" }, On(lord).SaidAt(Key.Period));
        }

        /// <summary>Ctrl plus Period opens the hero's own page, whatever the arrows have chosen.</summary>
        [Fact]
        public void CtrlPeriod_GoesToTheHerosPage()
        {
            ScreenInPlay play = On(_screen.AddCapturedLord("dey Meroc"));
            play.SaidAt(Key.Right);

            Assert.Equal(new[] { "Page of dey Meroc" }, play.SaidAt(Key.Period, Key.LeftControl));
        }

        /// <summary>
        /// Your own card has neither button, and nor has a hero's on the other side. Period reads
        /// your hit points. On the other side the screen has nothing over the health bar.
        /// </summary>
        [Fact]
        public void AHeroWithoutTheButtons_HasNothingToPress()
        {
            var guest = new FakePartyRow("Ellea", 1) { IsHero = true, HeroHealthHint = FakePartyRow.HitPoints(9, 100), Screen = _screen };
            _screen.OtherPartyTroops.Add(guest);
            FakePartyRow you = _screen.MainPartyTroops[0];

            foreach (FakePartyRow hero in new[] { guest, you })
            {
                ScreenInPlay play = On(hero);
                Assert.Empty(play.SaidAt(Key.Right));
                Assert.Empty(play.SaidAt(Key.Left));
                Assert.Equal(new[] { "No upgrades for this troop." }, play.SaidAt(Key.U));
                Assert.Equal(
                    new[] { hero == you ? "Hit Points: 40/100. Max. Hit Points: 100. Base: +100" : "No details." }, play.SaidAt(Key.Period));
            }
        }

        /// <summary>
        /// Troops and prisoners who are no heroes keep their keys. A stack of prisoners has the
        /// button that recruits, as a hero does, and there Period has never read it.
        /// </summary>
        [Fact]
        public void TroopsAndTheirPrisoners_AreAsBefore()
        {
            var troop = new FakePartyRow("Imperial Recruit", 8) { NumOfReadyToUpgradeTroops = 8, Screen = _screen };
            troop.Upgrades.Add(new FakeUpgradeTarget("Imperial Infantryman") { Of = troop, Hint = new FakeBasicTooltip(() => "Required gold: 25") });
            _screen.MainPartyTroops.Add(troop);
            var looters = new FakePartyRow("Looter", 4)
            {
                IsPrisoner = true, IsPrisonerOfPlayer = true, IsRecruitablePrisoner = true, IsTroopRecruitable = true, NumOfRecruitablePrisoners = 1,
                Screen = _screen,
            };
            _screen.MainPartyPrisoners.Add(looters);
            var play = new ScreenInPlay(Descriptor(), _screen, Log);

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Path 1 of 1: Imperial Infantryman" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Path 1: Required gold: 25" }, play.SaidAt(Key.Period));
            Assert.Equal(new[] { "Upgraded one." }, play.SaidAt(Key.U));

            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Prisoners cannot upgrade. Recruit them into your party first." }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
            Assert.Equal(new[] { "Recruited one Looter." }, play.SaidAt(Key.U));
        }

        /// <summary>The opening tells of the hero's keys too, and it is no longer than it was: 334 letters and signs, with the other side left out.</summary>
        [Fact]
        public void TheOpening_TellsWhatTheKeysDoOnAHero()
        {
            string hint = Descriptor().DynamicAttachHint!(_screen, Log)!;

            Assert.Equal(
                "Up and down browse all rosters. Space moves one to the other side. Left and Right go through a troop's "
                + "upgrade paths or what you can do with a hero, U does the one you heard, or recruits one prisoner when the "
                + "row says recruitable now. Period reads details, Ctrl and Period opens the encyclopedia page. "
                + "Enter confirms, Escape cancels.",
                hint);
            Assert.True(hint.Length <= 334, $"{hint.Length} letters and signs");
        }
    }
}
