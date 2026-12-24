using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Fakes.ClanEntries;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What stands behind the rows of the clan screen (round 166): Period reads what the mouse shows
    /// over the picture, the number or the button that a row names, and Ctrl plus Period opens the
    /// page that a click on the picture opens. H goes from one list of names to the next. What the
    /// rows themselves say is held in ClanSourceTests. The tests' tooltips name the thing the mouse
    /// is over, and in brackets what the screen hands the game beside it.
    /// </summary>
    public sealed class ClanHoversTests : ClanScreenTests
    {
        private const string Nothing = "No details.";

        private const string NoPage = "No encyclopedia entry here.";

        [Fact]
        public void TheClansLeader_ReadsThePortraitsTooltip_AndOpensThePage()
        {
            ScreenInPlay play = On("Leader: Polmarc");

            Assert.Equal("Polmarc (False)", Period(play));
            Assert.Equal("Page of Polmarc", Page(play));
        }

        /// <summary>One tooltip lies over the tier, the renown and the bar under both: how far it is, and what the next tier brings.</summary>
        [Theory]
        [InlineData("Clan Tier: 2")]
        [InlineData("Renown: 350 of 600")]
        public void TheTierAndTheRenown_ReadWhatTheNextTierBrings(string row) =>
            Assert.Equal("Renown: 350. Next Tier: 600. Next Tier Bonus: Party Size +15", Period(On(row)));

        /// <summary>
        /// A row of the list reads what it names, and so does the first row of its panel: a person, a
        /// place, a workshop. An alley's picture is that of the one of the clan who leads it.
        /// </summary>
        [Theory]
        [InlineData("Gudra", "Gudra (True)", "Page of Gudra")]
        [InlineData("Galend", "The settlement Galend ()", "Page of Galend")]
        [InlineData("Brewery", "The workshop Brewery ()", NoPage)]
        [InlineData("Backstreet", "Gudra (True)", NoPage)]
        [InlineData("Polmarc's Party", Nothing, NoPage)]
        [InlineData("Influential", Nothing, NoPage)]
        public void AnEntry_ReadsWhatItNames_InTheListAndOnItsPanel(string entry, string tooltip, string page)
        {
            ScreenInPlay play = On(entry);
            Assert.Equal(tooltip, Period(play));
            Assert.Equal(page, Page(play));

            play.SaidAt(Key.Right);
            play.GoToTheRow(entry);
            Assert.Equal(tooltip, Period(play));
            Assert.Equal(page, Page(play));
        }

        /// <summary>Over a child's picture the mouse shows nothing. The page opens as ever.</summary>
        [Fact]
        public void AChild_HasNoTooltip_AndStillAPage()
        {
            Clan.ClanMembers.Companions.Single().IsChild = true;
            ScreenInPlay play = On("Gudra, In your party");

            Assert.Equal(Nothing, Period(play));
            Assert.Equal("Page of Gudra", Page(play));
        }

        /// <summary>
        /// On a member's panel each row reads what lies over it: a button's hint, which says more than
        /// the mod's short word for the icon, and what a skill is good for. A trait's row has said it all.
        /// </summary>
        [Theory]
        [InlineData("In your party", Nothing)]
        [InlineData("Talk", "Start a conversation with this clan member.")]
        [InlineData("Recall to your party", "Recall this member to your party.")]
        [InlineData("Show on map", "Show hero's location on map.")]
        [InlineData("Change name", Nothing)]
        [InlineData("Traits, heading", Nothing)]
        [InlineData("Mercy 1. Merciful. An aversion to suffering", Nothing)]
        [InlineData("Skills, heading", Nothing)]
        [InlineData("Medicine 62", "Medicine\nHealing the wounded.")]
        public void OnAMembersPanel_EachRowReadsWhatLiesOverIt_AndOpensTheirPage(string row, string tooltip)
        {
            FakeLord gudra = Clan.ClanMembers.Companions.Single();
            gudra.IsRecallVisible = true;
            gudra.CanShowLocationOfHero = true;
            gudra.IsFamilyMember = true;
            gudra.Skills[2] = new FakeEncyclopediaSkill("Medicine", "Medicine", 62, "Healing the wounded.");
            ScreenInPlay play = InThePanelOf("Gudra", row);

            Assert.Equal(tooltip, Period(play));
            Assert.Equal("Page of Gudra", Page(play));
        }

        /// <summary>
        /// The place that a member governs is a link on the screen, with nothing over it. A click
        /// there opens the place's page, and so does the key: the one row of their panel that does
        /// not open their own.
        /// </summary>
        [Fact]
        public void ThePlaceAMemberGoverns_OpensThePlacesPage()
        {
            ScreenInPlay play = InThePanelOf("Ira", "Governor of " + GalendLink);

            Assert.Equal(Nothing, Period(play));
            Assert.Equal("Settlement-town_V5", Page(play));
            play.GoToTheRow("Governing at Galend");
            Assert.Equal("Page of Ira", Page(play));
        }

        /// <summary>A greyed-out button has said its reason with its row, and the key does not say it again.</summary>
        [Fact]
        public void AGreyedOutButtonsReason_IsNotSaidTwice()
        {
            FakeLord gudra = Clan.ClanMembers.Companions.Single();
            gudra.IsTalkEnabled = false;
            gudra.TalkHint.HintText = "You cannot talk to them now.";
            FakeFief galend = Clan.ClanFiefs.Settlements.Single();
            galend.IsSendMembersEnabled = false;
            galend.SendMembersHint.HintText = "The town is under siege.";

            Assert.Equal(Nothing, Period(InThePanelOf("Gudra", "Talk, disabled: You cannot talk to them now")));
            Assert.Equal(Nothing, Period(InThePanelOf("Galend", "Send members, disabled: The town is under siege")));
        }

        /// <summary>
        /// The small picture of an army says whose it is, in the list. It is there only while the
        /// party is in one. Over the leader's portrait the game shows nothing (ClanPartyTuple prefab
        /// and ClanPartyItemVM, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyInAnArmy_ReadsWhoseItIs()
        {
            FakeParty party = Clan.ClanParties.Parties[0];
            party.IsInArmy = true;
            party.InArmyText = "In Army";
            party.InArmyHint.HintText = "This party is in Derthert's army.";

            Assert.Equal("This party is in Derthert's army.", Period(On("Polmarc's Party")));
            Assert.Equal("This party is in Derthert's army.", Period(InThePanelOf("Polmarc's Party", "Polmarc's Party, 12 / 85, In Army")));

            party.IsInArmy = false;
            Assert.Equal(Nothing, Period(On("Polmarc's Party")));
        }

        /// <summary>Over each number of a party its troops of that kind lie by name. A kind that it has none of is an empty list, and stays out.</summary>
        [Fact]
        public void APartysTroops_AreReadByName()
        {
            Assert.Equal(
                "Infantry. Imperial Recruit: 5. Imperial Infantryman: 3. Archers. Imperial Archer: 3. Cavalry. Imperial Equite: 1",
                Period(InThePanelOf("Polmarc's Party", "Infantry 8")));
        }

        /// <summary>A leader whose party is still to be made stands in the list without troops, and without the game's lists of them.</summary>
        [Fact]
        public void APartyStillToBeMade_HasNoTroopsToRead()
        {
            Clan.ClanParties.Parties.Add(new FakeParty(Clan.ClanParties, "Ellea's Party")
            {
                Party = null, Leader = new FakeHeroOfAClan("Ellea", clan: string.Empty), InfantryCount = 0, RangedCount = 0, CavalryCount = 0,
                InfantryHint = null, RangedHint = null, CavalryHint = null, HorseArcherHint = null, AutoRecruitmentHint = null,
            });

            Assert.Equal(Nothing, Period(InThePanelOf("Ellea's Party", "Infantry 0")));
        }

        /// <summary>The rest of a party's panel: the crown on a role no one holds, the wage, its limit, and a garrison's own recruiting.</summary>
        [Theory]
        [InlineData("Polmarc's Party", "Surgeon: not assigned", "Party leader is default for unassigned roles")]
        [InlineData("Polmarc's Party", "Scout: Ellea", Nothing)]
        [InlineData("Polmarc's Party", "Allow raiding villages", Nothing)]
        [InlineData("Polmarc's Party", "Change leader", "Change Party Leader")]
        [InlineData("Garrison of Galend", "Auto Recruitment",
            "If auto recruitment is enabled, the garrison will recruit troops from notables in the town center and nearby villages.")]
        [InlineData("Garrison of Galend", "Party Wage: 120/600", "Party Wage. Troops: 150. Drill Master: -30")]
        [InlineData("Garrison of Galend", "Current Limit",
            "If limit is lower than current wage, party will not recruit troops until wage is reduced to the limit. "
                + "If limit is higher than current wage, party will keep recruiting.")]
        public void OnAPartysPanel_EachRowReadsWhatLiesOverIt(string party, string row, string tooltip) =>
            Assert.Equal(tooltip, Period(InThePanelOf(party, row)));

        /// <summary>While the map's actions are locked the game puts its reason in the place of these hints, and the rows have said it.</summary>
        [Theory]
        [InlineData("Auto Recruitment")]
        [InlineData("Current Limit")]
        public void WhileAPartysActionsAreLocked_TheReasonIsNotSaidTwice(string row)
        {
            LockActions(Clan.ClanParties.Garrisons.Single());

            Assert.Equal(Nothing, Period(InThePanelOf("Garrison of Galend", row)));
        }

        /// <summary>What a number of a place is made of lies over it (the owner's word), and over a profit wherever the game gives it something.</summary>
        [Fact]
        public void AFiefsNumbers_ReadWhatMakesThemUp()
        {
            FakeFief galend = Clan.ClanFiefs.Settlements.Single();
            galend.ItemProperties[1].Hint = Tooltip(FakeTooltipRow.Title("Loyalty"), new FakeTooltipRow("Security", "-1"));
            galend.ProfitItemProperties[1].Hint = Tooltip(FakeTooltipRow.Title("Tariffs"), new FakeTooltipRow("Caravans", "+100"));
            galend.TotalProfit.Hint = Tooltip(FakeTooltipRow.Title("Profit"), new FakeTooltipRow("Taxes", "+250"));

            Assert.Equal(Nothing, Period(InThePanelOf("Galend", "Prosperity: 3500")));
            Assert.Equal("Loyalty. Security: -1", Period(InThePanelOf("Galend", "Loyalty: 54")));
            Assert.Equal(Nothing, Period(InThePanelOf("Galend", "Taxes: +250")));
            Assert.Equal("Tariffs. Caravans: +100", Period(InThePanelOf("Galend", "Tariffs: +100")));
            Assert.Equal("Profit. Taxes: +250", Period(InThePanelOf("Galend", "Profit: +310")));
        }

        /// <summary>
        /// The governor's portrait lies in the fief's row of the list, and the mod reads it where it
        /// names the governor: on their row of the panel. Without one there is nothing.
        /// </summary>
        [Fact]
        public void TheGovernor_ReadsThePortraitsTooltip_AndOpensThePage()
        {
            ScreenInPlay play = InThePanelOf("Galend", "Governor: Ira");
            Assert.Equal("Ira (False)", Period(play));
            Assert.Equal("Page of Ira", Page(play));

            Clan.ClanFiefs.Settlements.Single().Governor = null;
            Assert.Equal(Nothing, Period(play));
            Assert.Equal(NoPage, Page(play));
        }

        /// <summary>A workshop's numbers, its two choices and its goods. What Manage Workshop says is its hint already.</summary>
        [Theory]
        [InlineData("Manage Workshop", Nothing)]
        [InlineData("Status: Halted, warning", "This workshop has not been producing for 3 days due to lack of raw materials in the town market.")]
        [InlineData("Current Capital: 10000", SharesItsProfits)]
        [InlineData("Daily Wage: 100", Nothing)]
        [InlineData("Get Input from the Warehouse",
            "If there are no raw materials in the warehouse, the workshop will buy raw materials from the market until the warehouse is restocked")]
        [InlineData("Store Outputs in the Warehouse", "When the warehouse is full, the workshop will sell the products to the town market")]
        [InlineData("Warehouse Capacity", Nothing)]
        [InlineData("Inputs: Grain", "Daily Change. Grain: -2.0")]
        [InlineData("Outputs: Beer", Nothing)]
        public void OnAWorkshopsPanel_EachRowReadsWhatLiesOverIt(string row, string tooltip)
        {
            Clan.ClanIncome.Incomes.Single().ItemProperties[0] = new FakeStat(
                "Status", "Halted", isWarning: true, "This workshop has not been producing for 3 days due to lack of raw materials in the town market.");

            Assert.Equal(tooltip, Period(InThePanelOf("Brewery", row)));
        }

        /// <summary>A supporter's picture has a tooltip, and a click on it opens nothing.</summary>
        [Fact]
        public void ASupporter_ReadsThePortraitsTooltip()
        {
            ScreenInPlay play = InThePanelOf("Influential (2)", "Gisela");

            Assert.Equal("Gisela (False)", Period(play));
            Assert.Equal(NoPage, Page(play));
        }

        /// <summary>Where the mouse shows nothing the row does not say already, both keys say that there is nothing more.</summary>
        [Theory]
        [InlineData(null, "Finance, heading")]
        [InlineData(null, "Denars: 5230")]
        [InlineData(null, "Companions (1 / 3), heading")]
        [InlineData(null, "Create New Party")]
        [InlineData("Galend", "Profit, heading")]
        [InlineData("Galend", "From Notables, heading")]
        [InlineData("Galend", "Change Governor")]
        [InlineData("Backstreet", "Troops: 3")]
        [InlineData("Backstreet", "Manage alley")]
        [InlineData("Influential (2)", "Each Influential supporter provides")]
        public void WhereThereIsNothingMore_BothKeysSaySo(string? panel, string row)
        {
            ScreenInPlay play = panel == null ? On(row) : InThePanelOf(panel, row);

            Assert.Equal(Nothing, Period(play));
            Assert.Equal(NoPage, Page(play));
        }

        /// <summary>The cards that an order brings up show nothing more at the mouse than a greyed-out card's reason, which its row says. The key stays silent there.</summary>
        [Fact]
        public void OverTheCards_TheKeyIsSilent()
        {
            ScreenInPlay play = InThePanelOf("Galend", "Send members");
            Assert.Equal("Assign your clan members to Galend", Period(play));
            Clan.CardSelectionPopup.Items.Add(new FakeCard { Title = "Gudra" });
            Clan.CardSelectionPopup.IsVisible = true;
            play.SaidAt(Key.Space);
            play.GoTo("Gudra");

            Assert.Empty(play.SaidAt(Key.Period));
        }

        /// <summary>
        /// The people and the villages of a fief's panel, each a picture with a name (the owner's
        /// word): every name has its own tooltip and its own page, as on the kingdom screen since
        /// round 165.
        /// </summary>
        [Theory]
        [InlineData("Bertold", "Bertold (False)")]
        [InlineData("Gisela", "Gisela (False)")]
        [InlineData("Ira", "Ira (False)")]
        [InlineData("Furbec", "The settlement Furbec ()")]
        public void EachNameOfAFiefsPanel_ReadsItsTooltip_AndOpensItsPage(string name, string tooltip)
        {
            ScreenInPlay play = InThePanelOf("Galend", name);

            Assert.Equal(tooltip, Period(play));
            Assert.Equal("Page of " + name, Page(play));
        }

        /// <summary>
        /// H passes over the names: from title to title, and from the last name of a list to what
        /// stands behind it, the button of the members and the governor.
        /// </summary>
        [Fact]
        public void TheHeadingKey_GoesFromListToList()
        {
            ScreenInPlay play = InThePanelOf("Galend", "Profit, heading");

            Assert.StartsWith("From Notables, heading", Heading(play));
            Assert.StartsWith("Members, heading", Heading(play));
            Assert.StartsWith("Send members", Heading(play));
            Assert.StartsWith("Villages, heading", Heading(play));
            Assert.StartsWith("Governor: Ira", Heading(play));
            Assert.Equal("No more headings.", Heading(play));
        }

        /// <summary>A title without a name is left out. The button beside the members' title stands on the screen all the same, and H finds it.</summary>
        [Fact]
        public void WhereNobodyIsThere_TheButtonStandsAlone()
        {
            FakeFief galend = Clan.ClanFiefs.Settlements.Single();
            galend.Notables.Clear();
            galend.Members.Clear();
            galend.VillagesOwned.Clear();
            ScreenInPlay play = InThePanelOf("Galend", "Profit, heading");

            Assert.StartsWith("Send members", Heading(play));
            Assert.StartsWith("Profit: +310", Assert.Single(play.SaidAt(Key.Up)));
            play.SaidAt(Key.Down);
            Assert.StartsWith("Governor: Ira", Heading(play));
        }

        private static string Period(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.Period));

        private static string Page(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.Period, Key.LeftControl));

        private static string Heading(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.H));

        /// <summary>The screen, with the cursor on the row of the list that begins so.</summary>
        private ScreenInPlay On(string row)
        {
            ScreenInPlay play = InPlay();
            play.GoToTheRow(row);
            return play;
        }
    }
}
