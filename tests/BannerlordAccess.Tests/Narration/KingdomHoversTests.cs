using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the mouse shows on the kingdom screen (round 164): Period reads it on the row that
    /// names the picture, the number or the bar it stands over, and Ctrl plus Period opens the page
    /// that a click on the picture opens. What the rows themselves say is held in
    /// KingdomSourceTests. The tests' tooltips name the thing the mouse is over, and in brackets
    /// what the screen hands the game beside it, which differs from one picture to the next.
    /// </summary>
    public sealed class KingdomHoversTests : ScreenBuilderTests
    {
        private const string Nothing = "No details.";

        private const string NoPage = "No encyclopedia entry here.";

        private readonly FakeKingdomScreen _kingdom = new FakeKingdomScreen();

        private readonly FakeGameTooltips _tooltips = new FakeGameTooltips();

        [Fact]
        public void TheKingdomsLeader_ReadsThePortraitsTooltip_AndOpensThePage()
        {
            ScreenInPlay play = On("Leader: Derthert");

            Assert.Equal("Derthert (False)", Period(play));
            Assert.Equal("Page of Derthert", Page(play));
        }

        /// <summary>
        /// The members and the fiefs of a clan, each a picture with a name (round 165, the owner's
        /// answer to Q126): every name has its own tooltip and its own page.
        /// </summary>
        [Theory]
        [InlineData("Derthert", "Derthert (False)", "Page of Derthert")]
        [InlineData("Aldric", "Aldric (False)", "Page of Aldric")]
        [InlineData("Pravend", "The settlement Pravend (True)", "Page of Pravend")]
        [InlineData("Sargot", "The settlement Sargot (True)", "Page of Sargot")]
        public void EachMemberAndEachFiefOfAClan_ReadsItsTooltip_AndOpensItsPage(string name, string tooltip, string page)
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 2, 2, 1650).WithMembers("Derthert", "Aldric").WithFiefs("Pravend", "Sargot");
            ScreenInPlay play = On(name);

            Assert.Equal(tooltip, Period(play));
            Assert.Equal(page, Page(play));
        }

        /// <summary>Where the game leaves a picture's tooltip empty, the key says that there is nothing more. The page opens all the same.</summary>
        [Fact]
        public void APictureWithoutATooltip_SaysThatThereIsNothingMore()
        {
            FakeKingdomClan clan = _kingdom.Clan.Add("dey Meroc", 1, 6, 2, 0, 1650).WithMembers("Derthert", "Aldric");
            _tooltips.ShowsNothing.Add(clan.Members[0].Hero!);
            ScreenInPlay play = On("Derthert");

            Assert.Equal(Nothing, Period(play));
            Assert.Equal("Page of Derthert", Page(play));
        }

        /// <summary>
        /// A fief is a picture on its row of the list and again in its panel: both read the
        /// fief's tooltip and open its page. The owner's portrait has the owner's.
        /// </summary>
        [Fact]
        public void TheChosenFief_ReadsItsTooltip_AndItsOwnersOnTheirRow()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);

            ScreenInPlay play = On("Fiefs, selector, Pravend");
            Assert.Equal("The settlement Pravend (True)", Period(play));
            Assert.Equal("Page of Pravend", Page(play));
            play.SaidAt(Key.Right);
            Assert.Equal("The settlement Sargot (True)", Period(play));
            Assert.Equal("Page of Sargot", Page(play));

            play = On("Sargot");
            Assert.Equal("The settlement Sargot (True)", Period(play));
            Assert.Equal("Page of Sargot", Page(play));

            play = On("Owner: Aldric");
            Assert.Equal("Aldric (False)", Period(play));
            Assert.Equal("Page of Aldric", Page(play));
        }

        /// <summary>What makes up a fief's number stands over it, and every village is a picture with a tooltip of its own.</summary>
        [Fact]
        public void AFiefsNumber_ReadsWhatMakesItUp_AndItsVillagesReadEachTooltip()
        {
            _kingdom.SetSelectedCategory(1);
            FakeKingdomFief pravend = _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            pravend.ItemProperties.Add(new FakeFiefStat
            {
                Name = "Loyalty",
                Value = "22",
                Hint = Tooltip(FakeTooltipRow.Title("Loyalty"), new FakeTooltipRow("Security", "-1")),
            });
            pravend.ItemProperties.Add(new FakeFiefStat { Name = "Garrison", Value = "220" });

            Assert.Equal("Loyalty. Security: -1", Period(On("Loyalty: 22")));
            Assert.Equal(Nothing, Period(On("Garrison: 220")));

            ScreenInPlay village = On("Ryibelet");
            Assert.Equal("The settlement Ryibelet (True)", Period(village));
            Assert.Equal("Page of Ryibelet", Page(village));
            village.SaidAt(Key.Down);
            Assert.Equal("The settlement Hertogea (True)", Period(village));
            Assert.Equal("Page of Hertogea", Page(village));
        }

        /// <summary>An army's row shows its leader's portrait, and its panel a picture of every party, with the troops in the tooltip.</summary>
        [Fact]
        public void AnArmy_ReadsItsLeadersTooltip_AndThatOfEachParty()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 2, 450, 80, "Near Pravend", "Besieging Sargot");

            ScreenInPlay play = On("Armies, selector, Derthert's Army");
            Assert.Equal("Derthert (False)", Period(play));
            Assert.Equal("Page of Derthert", Page(play));

            play = On("party 1");
            Assert.Equal("The troops of party 1 (True, False)", Period(play));
            Assert.Equal("Page of the leader of party 1", Page(play));
            play.SaidAt(Key.Down);
            Assert.Equal("The troops of party 2 (True, False)", Period(play));
            Assert.Equal("Page of the leader of party 2", Page(play));
        }

        /// <summary>
        /// Each kingdom of the diplomacy panel shows its leader's portrait, and over the tribute it
        /// pays who pays whom. Where nothing is paid the hint is empty.
        /// </summary>
        [Fact]
        public void AKingdomInDiplomacy_ReadsItsLeadersTooltip_ThenWhomItPays()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            truce.Faction1TributeText = "Paying 50 per day, 20 days remaining.";
            truce.Faction1TributeHint.HintText = "Vlandia is paying 50 as tribute to Sturgia, 20 days remaining.";

            ScreenInPlay play = On("Vlandia, leader Derthert");
            Assert.Equal("Derthert (False). Vlandia is paying 50 as tribute to Sturgia, 20 days remaining.", Period(play));
            Assert.Equal("Page of Derthert", Page(play));

            play = On("Sturgia, leader Raganvad");
            Assert.Equal("Raganvad (False)", Period(play));
            Assert.Equal("Page of Raganvad", Page(play));

            truce.Faction2TributeHint.HintText = "Sturgia is paying 80 as tribute to Vlandia, 5 days remaining.";
            Assert.Equal("Raganvad (False). Sturgia is paying 80 as tribute to Vlandia, 5 days remaining.", Period(play));
        }

        /// <summary>
        /// What a war strategy does stands over the choice, and the list that opens shows the same
        /// over each: Period reads it for the one chosen, also after Left and Right.
        /// </summary>
        [Fact]
        public void TheWarStrategy_ReadsWhatTheChosenOneDoes()
        {
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").IsBehaviorSelectionEnabled = true;
            FakeSelector strategies = _kingdom.Diplomacy.BehaviorSelection;
            strategies.ItemList[0].Hint = new FakeHint("There is no effect on decision making.");
            strategies.ItemList[1].Hint = new FakeHint("Your vassals will be more inclined to take defensive actions.");

            ScreenInPlay play = On("War Strategy, selector, Balanced");
            Assert.Equal("There is no effect on decision making.", Period(play));
            play.SaidAt(Key.Right);
            Assert.Equal("Your vassals will be more inclined to take defensive actions.", Period(play));
            Assert.Equal(NoPage, Page(play));
        }

        /// <summary>Some of the bars have a tooltip over either end, each about its own kingdom; the others have none.</summary>
        [Fact]
        public void ABarWithTooltips_ReadsThoseOfItsTwoEnds()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            truce.Stats.Add(new FakeWarStat("Total Strength", 5200, 4100));
            truce.Stats.Add(new FakeWarStat("Towns", 2, 1)
            {
                Faction1Hint = Tooltip(FakeTooltipRow.Title("Towns owned by Vlandia"), new FakeTooltipRow("Pravend", " ")),
                Faction2Hint = Tooltip(FakeTooltipRow.Title("Towns owned by Sturgia"), new FakeTooltipRow("Varcheg", " ")),
            });

            Assert.Equal(Nothing, Period(On("Total Strength: Vlandia 5200")));
            Assert.Equal("Towns owned by Vlandia. Pravend. Towns owned by Sturgia. Varcheg", Period(On("Towns: Vlandia 2, Sturgia 1")));
        }

        /// <summary>
        /// Where the mouse shows nothing the row does not say already, both keys say that there is
        /// nothing more: the tabs, a clan's row, the title over names, a line of text, a banner
        /// named by its hover, and a button, whose hover is the reason that the row says with it.
        /// </summary>
        [Theory]
        [InlineData(0, "Clans tab")]
        [InlineData(0, "Clans, selector, dey Meroc")]
        [InlineData(0, "dey Meroc, Clan Tier: 6")]
        [InlineData(0, "Members, heading")]
        [InlineData(0, "Support dey Meroc")]
        [InlineData(4, "Vlandia, At War, Battania")]
        [InlineData(4, "Clans: fen Derngil")]
        [InlineData(4, "For 32 days")]
        [InlineData(4, "Show recent events in this war")]
        [InlineData(4, "Leave Kingdom")]
        public void WhereThereIsNothingMore_BothKeysSaySo(int tab, string row)
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert");
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").Faction2OwnedClans.Add(new FakeDiplomacyFaction("fen Derngil"));
            _kingdom.SetSelectedCategory(tab);
            ScreenInPlay play = On(row);

            Assert.Equal(Nothing, Period(play));
            Assert.Equal(NoPage, Page(play));
        }

        private static FakeBasicTooltip Tooltip(params object[] rows) => new FakeBasicTooltip(() => rows.ToList());

        private static string Period(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.Period));

        private static string Page(ScreenInPlay play) => Assert.Single(play.SaidAt(Key.Period, Key.LeftControl));

        /// <summary>The screen, with the cursor on the row that begins so.</summary>
        private ScreenInPlay On(string row)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: _tooltips);
            var play = new ScreenInPlay(registry.Find(KingdomTypes.Management + "KingdomManagementVM")!, _kingdom, Log);
            for (int step = 0; step < 40; step++)
            {
                if (play.Said(play.Keys.MoveNext).Any(line => line.StartsWith(row, StringComparison.Ordinal)))
                {
                    return play;
                }
            }

            throw new InvalidOperationException($"The cursor never came to '{row}'.");
        }
    }
}
