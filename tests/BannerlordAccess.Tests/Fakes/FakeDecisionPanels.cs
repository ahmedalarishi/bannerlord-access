using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The decisions of a kingdom with the panel that the election popup shows on its left: one
    /// of ten, by the decision's kind (the item view models beside DecisionItemBaseVM and the
    /// panels' prefabs, read from the game's code and files, v1.5.7). Each sets its kind as the
    /// game's constructor does, and holds what its panel shows.
    /// </summary>
    internal static class DecisionPanelTypes
    {
        public const string Items = KingdomTypes.Management + "Decisions.ItemTypes.";
    }

    /// <summary>A kingdom of the campaign itself: the game names it on a decision's panel by its banner alone.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Kingdom")]
    internal sealed class FakeCampaignKingdom
    {
        public FakeCampaignKingdom(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    /// <summary>A settlement as a picture with its name under it: a village of a town, a fief of a clan.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaSettlementVM")]
    internal sealed class FakeEncyclopediaSettlement
    {
        private readonly FakePlace _settlement;

        public FakeEncyclopediaSettlement(string name)
        {
            NameText = name;
            _settlement = new FakePlace(name);
        }

        public string NameText { get; }
    }

    /// <summary>A vote on a policy: the policy's name, its description and its effects, as the Policies tab shows them.</summary>
    [StandsFor(DecisionPanelTypes.Items + "PolicyDecisionItemVM")]
    internal sealed class FakePolicyDecision : FakeDecision
    {
        public FakePolicyDecision()
        {
            DecisionType = 3;
        }

        public string NameText { get; set; } = "Serfdom";

        public string PolicyDescriptionText { get; set; } = "Tenants are forbidden from leaving the lands of their lords without notice.";

        public List<FakeStringItemWithHint> PolicyEffectList { get; } = new List<FakeStringItemWithHint>
        {
            new FakeStringItemWithHint("More food from villages"),
            new FakeStringItemWithHint("Less loyalty in towns"),
        };
    }

    /// <summary>
    /// A vote on who gets a town or a castle: its name, the "Details" over its owner and its
    /// numbers, each number beside a picture with a tooltip over it, then its notables and its
    /// villages (SettlementDecisionPanel, read from the game's files, v1.5.7). The game words the
    /// walls' tooltip as a text of its own, the others as rows with a title.
    /// </summary>
    [StandsFor(DecisionPanelTypes.Items + "SettlementDecisionItemVM")]
    internal sealed class FakeSettlementDecision : FakeDecision
    {
        public FakeSettlementDecision()
        {
            DecisionType = 1;
        }

        public string SettlementName { get; set; } = "Pravend";

        public string DetailsText { get; set; } = "Details";

        public string OwnerText { get; set; } = "Owner";

        public FakeHeroVM Owner { get; set; } = new FakeHeroVM("Derthert");

        public string WallsText { get; set; } = "2";

        public FakeBasicTooltip WallsHint { get; set; } = new FakeBasicTooltip(() => "Walls\nLevel 2");

        public string LoyaltyText { get; set; } = "60";

        public FakeBasicTooltip LoyaltyHint { get; set; } = Breakdown("Loyalty", "60.4", "+1.5 Governor");

        public string ProsperityText { get; set; } = "5123";

        public FakeBasicTooltip ProsperityHint { get; set; } = Breakdown("Prosperity", "5123.25", "+2 Base");

        public string MilitasText { get; set; } = "120";

        public FakeBasicTooltip MilitasHint { get; set; } = Breakdown("Militia", "120", "+1 Base");

        public string SecurityText { get; set; } = "45.5";

        public FakeBasicTooltip SecurityHint { get; set; } = Breakdown("Security", "45.5", "-0.5 Garrison");

        public string GarrisonText { get; set; } = "210";

        public FakeBasicTooltip GarrisonHint { get; set; } = Breakdown("Garrison", "210", "+3 Recruits");

        public string FoodText { get; set; } = "45.0";

        public FakeBasicTooltip FoodHint { get; set; } = Breakdown("Food", "45", "-4 Townsfolk");

        public bool HasNotables { get; set; } = true;

        public string NotableCharactersText { get; set; } = "Notable Characters";

        public List<FakeHeroVM> NotableCharacters { get; } = new List<FakeHeroVM> { new FakeHeroVM("Ira"), new FakeHeroVM("Bortun") };

        public string BoundSettlementText { get; set; } = "Villages";

        public List<FakeEncyclopediaSettlement> BoundVillages { get; } = new List<FakeEncyclopediaSettlement>
        {
            new FakeEncyclopediaSettlement("Ulbas"),
            new FakeEncyclopediaSettlement("Tirby"),
        };

        /// <summary>A number's tooltip as the game builds it: its name and value as the title, then what makes it up.</summary>
        private static FakeBasicTooltip Breakdown(string name, string value, string part) =>
            new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow(name, value, title: true), new FakeTooltipRow(string.Empty, part) });
    }

    /// <summary>
    /// A vote on expelling a clan: its name, what the encyclopedia says of it with its renown, its
    /// leader, its two numbers beside pictures, its members and its fiefs (ClanExpelDecisionPanel,
    /// read from the game's files, v1.5.7).
    /// </summary>
    [StandsFor(DecisionPanelTypes.Items + "ExpelClanDecisionItemVM")]
    internal sealed class FakeExpelClanDecision : FakeDecision
    {
        public FakeExpelClanDecision()
        {
            DecisionType = 2;
        }

        public string NameText { get; set; } = "dey Meroc";

        public string InformationText { get; set; } = "A small clan of the hills. Renown: 320";

        public string LeaderText { get; set; } = "Leader";

        public FakeHeroVM Leader { get; set; } = new FakeHeroVM("Meroc");

        public string ProsperityText { get; set; } = "23000";

        public FakeBasicTooltip ProsperityHint { get; set; } =
            new FakeBasicTooltip(() => new List<object> { FakeTooltipRow.Title("Prosperity"), new FakeTooltipRow("Meroc", "23000") });

        public string StrengthText { get; set; } = "345.5";

        public FakeBasicTooltip StrengthHint { get; set; } =
            new FakeBasicTooltip(() => new List<object> { FakeTooltipRow.Title("Strength"), new FakeTooltipRow("Meroc's Party", "345.5") });

        public string MembersText { get; set; } = "Members";

        public List<FakeHeroVM> Members { get; } = new List<FakeHeroVM> { new FakeHeroVM("Ealric"), new FakeHeroVM("Ylda") };

        public string SettlementsText { get; set; } = "Fiefs";

        public List<FakeEncyclopediaSettlement> Fiefs { get; } = new List<FakeEncyclopediaSettlement> { new FakeEncyclopediaSettlement("Haringoth Castle") };
    }

    /// <summary>
    /// A vote on the next ruler: the kingdom's towns and castles, each a title with its count
    /// glued on, as the game writes it, over their names; its total strength; its active policies
    /// (KingSelectionDecisionPanel, read from the game's files, v1.5.7). The game writes the names
    /// as encyclopedia links.
    /// </summary>
    [StandsFor(DecisionPanelTypes.Items + "KingSelectionDecisionItemVM")]
    internal sealed class FakeKingSelectionDecision : FakeDecision
    {
        public FakeKingSelectionDecision()
        {
            DecisionType = 6;
        }

        public string NameText { get; set; } = "Vlandia Ruler Election";

        public string SettlementsText { get; set; } = "Settlements(2)";

        public string SettlementsListText { get; set; } =
            "<a style=\"Link.Settlement\" href=\"event:Settlement-town_V1\"><b>Pravend</b></a>, "
            + "<a style=\"Link.Settlement\" href=\"event:Settlement-town_V2\"><b>Sargot</b></a>";

        public string CastlesText { get; set; } = "Castles(1)";

        /// <summary>None where the realm has no castle: the game writes the text with the first one.</summary>
        public string? CastlesListText { get; set; } = "<a style=\"Link.Settlement\" href=\"event:Settlement-castle_V1\"><b>Haringoth Castle</b></a>";

        public string TotalStrengthText { get; set; } = "Total Strength";

        public int TotalStrength { get; set; } = 12000;

        public string ActivePoliciesText { get; set; } = "Active Policies";

        public string ActivePoliciesListText { get; set; } = "Feudal Inheritance, Serfdom";
    }

    /// <summary>
    /// What the six panels of a decision between two kingdoms have alike: a title, a description,
    /// the two kingdoms' banners with the other one's other wars beside its banner, the leaders,
    /// and the bars that compare the two (DeclareWarDecisionPanel and the five beside it, the same
    /// but for their description and the picture between the banners, read from the game's files,
    /// v1.5.7). The game declares these on each of the six, and on no type that they share: this
    /// part stands for none of its own, and the fake contract holds it to each fake built on it.
    /// </summary>
    internal abstract class FakeKingdomsDecision : FakeDecision
    {
        protected FakeKingdomsDecision(int kind, string name)
        {
            DecisionType = kind;
            NameText = name;
        }

        public string NameText { get; set; }

        public FakeCampaignKingdom TargetFaction { get; set; } = new FakeCampaignKingdom("Battania");

        public string LeaderText { get; set; } = "Leader";

        public FakeHeroVM? SourceFactionLeader { get; set; } = new FakeHeroVM("Derthert");

        public FakeHeroVM TargetFactionLeader { get; set; } = new FakeHeroVM("Caladog");

        public List<FakeWarStat> ComparedStats { get; } = new List<FakeWarStat>
        {
            new FakeWarStat("Strength", 5200, 4100),
            new FakeWarStat("Armies", 2, 1),
        };

        public List<FakeDiplomacyFaction> TargetFactionOtherWars { get; } = new List<FakeDiplomacyFaction>();

        /// <summary>Shown while the other kingdom has other wars, as the game sets it.</summary>
        public bool IsTargetFactionOtherWarsVisible => TargetFactionOtherWars.Count > 0;
    }

    /// <summary>A vote on declaring war: your kingdom on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "DeclareWarDecisionItemVM")]
    internal sealed class FakeDeclareWarDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _sourceFaction;
#pragma warning restore CS0414

        public FakeDeclareWarDecision()
            : base(4, "War Declaration")
        {
            _sourceFaction = new FakeCampaignKingdom("Vlandia");
        }

        public string WarDescriptionText { get; set; } = "Declare War Against Battania";
    }

    /// <summary>A vote on making peace: your kingdom on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "MakePeaceDecisionItemVM")]
    internal sealed class FakeMakePeaceDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _sourceFaction;
#pragma warning restore CS0414

        public FakeMakePeaceDecision()
            : base(5, "Peace Proposal")
        {
            _sourceFaction = new FakeCampaignKingdom("Vlandia");
        }

        public string PeaceDescriptionText { get; set; } = "Make Peace with Battania";
    }

    /// <summary>A vote on an alliance: your kingdom on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "StartAllianceDecisionItemVM")]
    internal sealed class FakeStartAllianceDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _sourceFaction;
#pragma warning restore CS0414

        public FakeStartAllianceDecision()
            : base(7, "Alliance Proposal")
        {
            _sourceFaction = new FakeCampaignKingdom("Vlandia");
        }

        public string StartAllianceDescriptionText { get; set; } = "Form an Alliance with the Battania";
    }

    /// <summary>A vote on answering an ally's call to war: the kingdom that calls on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "AcceptingCallToWarAgreementDecisionItemVM")]
    internal sealed class FakeAcceptCallToWarDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _callingKingdom;
#pragma warning restore CS0414

        public FakeAcceptCallToWarDecision()
            : base(8, "Answer Call to War")
        {
            _callingKingdom = new FakeCampaignKingdom("Sturgia");
        }

        public string AcceptCallToWarAgreementDescriptionText { get; set; } =
            "Answer the Call of the Sturgia to Declare War on the Battania";
    }

    /// <summary>A vote on calling an ally to war: the kingdom called on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "ProposeCallToWarAgreementDecisionItemVM")]
    internal sealed class FakeProposeCallToWarDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _calledKingdom;
#pragma warning restore CS0414

        public FakeProposeCallToWarDecision()
            : base(9, "Issue Call To War")
        {
            _calledKingdom = new FakeCampaignKingdom("Sturgia");
        }

        public string ProposeCallToWarAgreementDescriptionText { get; set; } =
            "Call on the Sturgia to Declare War on the Battania";
    }

    /// <summary>A vote on a trade agreement: your kingdom on the left.</summary>
    [StandsFor(DecisionPanelTypes.Items + "TradeAgreementDecisionItemVM")]
    internal sealed class FakeTradeAgreementDecision : FakeKingdomsDecision
    {
#pragma warning disable CS0414 // the game's private member, read by the mod through reflection
        private readonly FakeCampaignKingdom _sourceFaction;
#pragma warning restore CS0414

        public FakeTradeAgreementDecision()
            : base(10, "Trade Agreement")
        {
            _sourceFaction = new FakeCampaignKingdom("Vlandia");
        }

        public string TradeAgreementDescriptionText { get; set; } = "Trade Agreement with Battania";
    }
}
