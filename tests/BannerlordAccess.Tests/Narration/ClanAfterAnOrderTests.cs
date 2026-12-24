using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Fakes.ClanEntries;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The clan screen once an order has gone through (round 166): a governor, members sent, a new
    /// leader, an alley given up. The game makes the entries of all four tabs anew then and chooses
    /// the first of each (ClanManagementVM.RefreshCategoryValues, read from the game's code, v1.5.7).
    /// Before, an open panel went on reading the entry that the game had thrown away, and beside it
    /// the governor's button of another fief. What the rows say is held in ClanSourceTests.
    /// </summary>
    public sealed class ClanAfterAnOrderTests : ScreenBuilderTests
    {
        private readonly FakeClan _clan = Everything();

        /// <summary>A castle behind the town of Galend: after an order the game chooses the town.</summary>
        private FakeFief AddOcsHall()
        {
            var hall = new FakeFief(_clan.ClanFiefs, "Ocs Hall");
            _clan.ClanFiefs.Castles.Add(hall);
            return hall;
        }

        /// <summary>The screen, with the cursor on the row that says this in the panel of that entry.</summary>
        private ScreenInPlay InThePanelOf(string entry, string row)
        {
            ScreenInPlay play = InPlay();
            play.GoTo(entry);
            Assert.Equal(entry + ". Left goes back.", Assert.Single(play.SaidAt(Key.Right)));
            play.GoTo(row);
            return play;
        }

        /// <summary>What is said as the row's button brings up the game's cards, a card is confirmed, and the game does what it says.</summary>
        private string[] AfterTheCards(ScreenInPlay play, System.Action asTheGameDoes)
        {
            _clan.CardSelectionPopup.IsVisible = true;
            _clan.CardSelectionPopup.IsDoneEnabled = true;
            play.SaidAt(Key.Space);
            play.SaidAtEnter();
            return play.Said(() =>
            {
                _clan.CardSelectionPopup.IsVisible = false;
                asTheGameDoes();
            });
        }

        private ScreenInPlay InPlay()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return new ScreenInPlay(registry.Find(ClanTypes.Management + "ClanManagementVM")!, _clan, Log);
        }

        /// <summary>
        /// The whole way: the game's cards come up over the panel, the choice is confirmed, and the
        /// panel reads the fief as it is now. The button beside the governor is about the fief that
        /// the game has chosen, so the panel's own is chosen again.
        /// </summary>
        [Fact]
        public void ThePanelGoesOnWithItsOwnFief_AsItIsNow()
        {
            AddOcsHall();
            ScreenInPlay play = InThePanelOf("Ocs Hall", "Assign Governor");

            string[] said = AfterTheCards(play, () =>
            {
                _clan.RefreshCategoryValues();
                FakeFief asItIsNow = _clan.ClanFiefs.Castles.Single();
                asItIsNow.HasGovernor = true;
                asItIsNow.Governor = new FakeHeroVM("Ellea");
            });

            Assert.Equal(new[] { "Done." }, said);
            Assert.Same(_clan.ClanFiefs.Castles.Single(), _clan.ClanFiefs.CurrentSelectedFief);
            Assert.StartsWith("Governor: Ellea", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Change Governor", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>The panel chooses its entry again where the game has made it anew, and at no other time: a click on another entry stands.</summary>
        [Fact]
        public void AClickOnAnotherEntry_IsNotUndone()
        {
            AddOcsHall();
            ScreenInPlay play = InThePanelOf("Ocs Hall", "Governor");
            FakeFief galend = _clan.ClanFiefs.Settlements.Single();

            Assert.Empty(play.Said(galend.OnSettlementSelection));
            Assert.Empty(play.Said(() => { }));

            Assert.Same(galend, _clan.ClanFiefs.CurrentSelectedFief);
        }

        /// <summary>An alley given up, a party disbanded: its panel has nothing to say any more, and the list is back.</summary>
        [Fact]
        public void WhereTheEntryIsGone_TheListIsBack_OnTheRowInItsPlace()
        {
            ScreenInPlay play = InThePanelOf("Backstreet", "Manage alley");

            string[] said = AfterTheCards(play, () =>
            {
                _clan.ClanIncome.Alleys.Clear();
                _clan.ClanIncome.AlleysText = "Alleys (0)";
                _clan.RefreshCategoryValues();
            });

            Assert.Equal(2, said.Length);
            Assert.Equal("Done.", said[0]);
            Assert.StartsWith("Supporters (2), heading", said[1]);
            Assert.StartsWith("Alleys (0), heading", Assert.Single(play.SaidAt(Key.Up)));
        }

        /// <summary>Left comes back to the entry's row, though the game has made it anew and another one stands in front of it.</summary>
        [Fact]
        public void LeftComesBackToTheEntrysRow_WhereverItStandsNow()
        {
            ScreenInPlay play = InThePanelOf("Gudra's Party", "Change leader");
            play.Said(() =>
            {
                _clan.ClanParties.Parties.Insert(1, new FakeParty(_clan.ClanParties, "Ellea's Party"));
                _clan.RefreshCategoryValues();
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
                _clan.ClanParties.Parties.Add(new FakeParty(_clan.ClanParties, "Ellea's Party"));
                _clan.RefreshCategoryValues();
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
                _clan.RefreshCategoryValues();
                _clan.ClanParties.Parties[0].HasCompanion = false;
            });

            Assert.StartsWith("Allow donating troops to garrisons", Assert.Single(play.SaidAt(Key.Up)));
            Assert.StartsWith("Change leader", Assert.Single(play.SaidAt(Key.Down)));
        }

        /// <summary>
        /// The leader of a party that is still to be made stands among the parties, without a party.
        /// The same person has a row among the members, and it is another row.
        /// </summary>
        [Fact]
        public void ALeaderWhosePartyIsStillToBeMade_IsAnotherRowThanTheMember()
        {
            _clan.ClanParties.Parties.Add(new FakeParty(_clan.ClanParties, "Gudra the leader")
            {
                Party = null, Leader = _clan.ClanMembers.Companions.Single().GetHero(),
            });
            ScreenInPlay play = InThePanelOf("Gudra the leader", "Change leader");

            Assert.StartsWith("Gudra the leader", Assert.Single(play.SaidAt(Key.Left)));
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
            _clan.ClanIncome.SupporterGroups.Add(new FakeSupporterGroup(_clan.ClanIncome, "Powerful", "0.50", "0.50", "Osric"));
            FakeLord ira = _clan.ClanMembers.Family[1];
            ira.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1));
            ira.Traits.Add(new FakeEncyclopediaTrait("Valor", "Valor", 2));
            _clan.ClanParties.Parties[0].AreNavalControlsVisible = true;
            ListSource source = KnownScreens.CreateClanSource(_clan, Log)!;
            if (panel != null)
            {
                string[] rows = Spoken(source);
                source.AdjustAt!(System.Array.FindIndex(rows, row => row.StartsWith(panel, System.StringComparison.Ordinal)), +1);
            }

            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }
    }
}
