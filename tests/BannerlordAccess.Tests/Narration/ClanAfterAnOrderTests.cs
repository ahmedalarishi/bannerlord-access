using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The clan screen once an order has gone through (round 166): a governor, members sent, a new
    /// leader, an alley given up. The game makes the entries of all four tabs anew then and chooses
    /// the first of each (ClanManagementVM.RefreshCategoryValues, read from the game's code, v1.5.7).
    /// Before, an open panel went on reading the entry that the game had thrown away, and beside it
    /// the governor's button of another fief. What the rows say is held in ClanSourceTests.
    /// </summary>
    public sealed class ClanAfterAnOrderTests : ClanScreenTests
    {
        /// <summary>A castle behind the town of Galend: after an order the game chooses the town.</summary>
        private FakeFief AddOcsHall()
        {
            var hall = new FakeFief(Clan.ClanFiefs, "Ocs Hall");
            Clan.ClanFiefs.Castles.Add(hall);
            return hall;
        }

        /// <summary>
        /// What is said as the row's button brings up the game's cards, a card is confirmed, and the
        /// game does what it says. Before most of it the game asks, over the cards, whether it shall be
        /// so. "Yes" does it while the question is still up, and only then the question goes
        /// (SingleQueryPopUpVM.ExecuteAffirmativeAction, read from the game's code, v1.5.7).
        /// </summary>
        /// <param name="asTheGameDoes">What the game does then, with <see cref="ShutTheCards"/> at its place in it.</param>
        private string[] AfterTheCards(ScreenInPlay play, System.Action asTheGameDoes, bool theGameAsks = true)
        {
            Clan.CardSelectionPopup.IsVisible = true;
            Clan.CardSelectionPopup.IsDoneEnabled = true;
            play.SaidAt(Key.Space);
            play.SaidAtEnter();
            if (!theGameAsks)
            {
                return play.Said(asTheGameDoes);
            }

            var question = new AQuestion();
            Assert.Equal("Question", play.Said(() => play.Keys.OnMovieLoaded("SingleQueryPopup", question)).First());
            return play.Said(() =>
            {
                asTheGameDoes();
                play.Keys.OnMovieReleased(question);
            });
        }

        private void ShutTheCards() => Clan.CardSelectionPopup.IsVisible = false;

        /// <summary>
        /// The whole way: the game's cards come up over the panel, the choice is confirmed, and the
        /// panel reads the fief as it is now. The button beside the governor is about the fief that
        /// the game has chosen, so the panel's own is chosen again. The cards go first there
        /// (ClanFiefsVM.OnGovernorSelectionOver, v1.5.7).
        /// </summary>
        [Fact]
        public void ThePanelGoesOnWithItsOwnFief_AsItIsNow()
        {
            AddOcsHall();
            ScreenInPlay play = InThePanelOf("Ocs Hall", "Assign Governor");

            string[] said = AfterTheCards(play, () =>
            {
                ShutTheCards();
                Clan.RefreshCategoryValues();
                Clan.ClanFiefs.Castles.Single().Governor = new FakeHeroVM("Ellea");
            });

            Assert.Equal(new[] { "Done.", "Clan" }, said);
            Assert.Same(Clan.ClanFiefs.Castles.Single(), Clan.ClanFiefs.CurrentSelectedFief);
            Assert.StartsWith("Governor: Ellea", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Change Governor", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>The panel chooses its entry again where the game has made it anew, and at no other time: a click on another entry stands.</summary>
        [Fact]
        public void AClickOnAnotherEntry_IsNotUndone()
        {
            AddOcsHall();
            ScreenInPlay play = InThePanelOf("Ocs Hall", "Governor");
            FakeFief galend = Clan.ClanFiefs.Settlements.Single();

            Assert.Empty(play.Said(galend.OnSettlementSelection));
            Assert.Empty(play.Said(() => { }));

            Assert.Same(galend, Clan.ClanFiefs.CurrentSelectedFief);
        }

        /// <summary>
        /// A new leader for an alley. The game asks nothing, and the cards go last, when the entries
        /// are new already (ClanFinanceAlleyItemVM.OnMemberSelection, v1.5.7).
        /// </summary>
        [Fact]
        public void WhereTheCardsGoLast_ThePanelGoesOnAllTheSame()
        {
            ScreenInPlay play = InThePanelOf("Backstreet", "Manage alley");

            string[] said = AfterTheCards(
                play,
                () =>
                {
                    Clan.RefreshCategoryValues();
                    ShutTheCards();
                },
                theGameAsks: false);

            Assert.Equal(new[] { "Done." }, said);
            play.SaidAt(Key.Up);
            Assert.StartsWith("Manage alley", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>
        /// An alley given up, a party disbanded: its panel has nothing to say any more, and the list is
        /// back. For an alley the cards go last here too.
        /// </summary>
        [Fact]
        public void WhereTheEntryIsGone_TheListIsBack_OnTheRowInItsPlace()
        {
            ScreenInPlay play = InThePanelOf("Backstreet", "Manage alley");

            string[] said = AfterTheCards(play, () =>
            {
                Clan.ClanIncome.Alleys.Clear();
                Clan.ClanIncome.AlleysText = "Alleys (0)";
                Clan.RefreshCategoryValues();
                ShutTheCards();
            });

            Assert.Equal(3, said.Length);
            Assert.Equal(new[] { "Done.", "Clan" }, said.Take(2));
            Assert.StartsWith("Supporters (2), heading", said[2]);
            Assert.StartsWith("Alleys (0), heading", Assert.Single(play.SaidAt(Key.Up)));
        }

        /// <summary>Left comes back to the entry's row, though the game has made it anew and another one stands in front of it.</summary>
        [Fact]
        public void LeftComesBackToTheEntrysRow_WhereverItStandsNow()
        {
            ScreenInPlay play = InThePanelOf("Gudra's Party", "Change leader");
            play.Said(() =>
            {
                Clan.ClanParties.Parties.Insert(1, new FakeParty(Clan.ClanParties, "Ellea's Party"));
                Clan.RefreshCategoryValues();
            });

            Assert.StartsWith("Gudra's Party, 12 / 85", Assert.Single(play.SaidAt(Key.Left)));
            Assert.StartsWith("Ellea's Party, 12 / 85", Assert.Single(play.SaidAt(Key.Up)));
        }

        /// <summary>A new party comes in above the button that made it, and the cursor stays on the button.</summary>
        [Fact]
        public void InTheList_TheCursorStaysOnItsRow()
        {
            ScreenInPlay play = InPlay();
            play.GoTo("Create New Party");

            play.Said(() =>
            {
                Clan.ClanParties.Parties.Add(new FakeParty(Clan.ClanParties, "Ellea's Party"));
                Clan.RefreshCategoryValues();
            });

            Assert.StartsWith("Garrison of Galend", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Create New Party", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>The same inside a panel: the roles come in above the last button once a companion is in the party.</summary>
        [Fact]
        public void InAPanel_TheCursorStaysOnItsRow()
        {
            ScreenInPlay play = InThePanelOf("Polmarc's Party", "Change leader");

            play.Said(() =>
            {
                Clan.RefreshCategoryValues();
                Clan.ClanParties.Parties[0].HasCompanion = false;
            });

            Assert.StartsWith("Allow donating troops to garrisons", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Change leader", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>A name's row is that person's: the cursor is with them though someone came in above, and their pictures are new.</summary>
        [Fact]
        public void OnAName_TheCursorStaysWithThePerson()
        {
            ScreenInPlay play = InThePanelOf("Galend", "Gisela");

            play.Said(() =>
            {
                Clan.ClanFiefs.Settlements.Single().Notables.Insert(0, new FakeHeroVM("Osric"));
                Clan.RefreshCategoryValues();
            });

            Assert.StartsWith("Bertold", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Gisela", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>
        /// The leader of a party that is still to be made stands among the parties, without a party.
        /// Their panel stays theirs after an order. And the same person has a row among the members,
        /// which is another row.
        /// </summary>
        [Fact]
        public void ALeaderWhosePartyIsStillToBeMade_KeepsTheirPanel_AndIsAnotherRowThanTheMember()
        {
            Clan.ClanParties.Parties.Add(new FakeParty(Clan.ClanParties, "Gudra the leader")
            {
                Party = null, Leader = Clan.ClanMembers.Companions.Single().GetHero(),
            });
            ScreenInPlay play = InThePanelOf("Gudra the leader", "Change leader");

            Assert.Empty(play.Said(Clan.RefreshCategoryValues));

            Assert.StartsWith("Gudra the leader", Assert.Single(play.SaidAt(Key.Left)));
        }

        /// <summary>
        /// Every town has an alley called "Backstreet" (the game's settlements, v1.5.7). The panel
        /// goes on with its own, and so do the button on it and the way back.
        /// </summary>
        [Fact]
        public void TwoAlleysOfOneName_AreNotTakenForEachOther()
        {
            Clan.ClanIncome.Alleys.Add(new FakeAlley(Clan.ClanIncome, "Backstreet", "Ocs Hall", "+20"));
            ScreenInPlay play = InPlay();
            play.GoToTheRow("Backstreet, Ocs Hall");
            play.SaidAt(Key.Right);
            play.GoToTheRow("Manage alley");

            play.Said(Clan.RefreshCategoryValues);

            Assert.Same(Clan.ClanIncome.Alleys[1], Clan.ClanIncome.CurrentSelectedAlley);
            Assert.StartsWith("Backstreet, Ocs Hall", Assert.Single(play.SaidAt(Key.Left)));
        }

        /// <summary>Every row says which one it is, in the list and in each panel. One that did not would be told by its place.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("Ira")]
        [InlineData("Gudra")]
        [InlineData("Polmarc's Party")]
        [InlineData("Garrison of Galend")]
        [InlineData("Galend")]
        [InlineData("Brewery")]
        [InlineData("Backstreet")]
        [InlineData("Influential")]
        public void EveryRowSaysWhichOneItIs(string? panel)
        {
            Clan.ClanIncome.SupporterGroups.Add(new FakeSupporterGroup(Clan.ClanIncome, "Powerful", "0.50", "0.50", "Osric"));
            FakeLord ira = Clan.ClanMembers.Family[1];
            ira.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1));
            ira.Traits.Add(new FakeEncyclopediaTrait("Valor", "Valor", 2));
            Clan.ClanParties.Parties[0].AreNavalControlsVisible = true;
            ListSource source = KnownScreens.CreateClanSource(Clan, new Pictures(Tooltips, Log), Log)!;
            if (panel != null)
            {
                string[] rows = Spoken(source);
                source.AdjustAt!(System.Array.FindIndex(rows, row => row.StartsWith(panel, System.StringComparison.Ordinal)), +1);
            }

            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }
    }
}
