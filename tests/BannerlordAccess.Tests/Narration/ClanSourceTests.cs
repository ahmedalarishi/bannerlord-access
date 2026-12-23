using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The clan screen against v1.5.7. Round 90 (user design): the list mirrors the sighted
    /// left lists, browsing a row selects it the way a sighted click does, Right opens the
    /// row's right-hand panel (its details and every button it has) and Left returns to the
    /// row. The clan's actions act on the tab's CURRENT selection (ClanMembersVM.OnTalkWithMember
    /// reads CurrentSelectedMember, the parties' leader and role popups read
    /// CurrentSelectedParty), so every action selects its row first. Party roles are assigned
    /// through the card popup the role button opens. Round 116, step 4 of the plan: every row
    /// of the list and of each panel is pinned; the fakes stand for the game's own view models,
    /// with the game's own texts in them, and the contract test holds them to the game. The
    /// list has been in the field since round 36 and the panels since round 90; P1 to P4 of
    /// docs/FIELD-TESTS.md still wait for the game. Since round 117 the panels follow the
    /// screen; where a line keeps the mod's own words, its comment names the owner's ruling
    /// in docs/DECISIONS.md.
    /// </summary>
    public class ClanSourceTests : ScreenBuilderTests
    {
        private const string Clan = "TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement.";

        private const string Collection = "TaleWorlds.CampaignSystem.ViewModelCollection.";

        [StandsFor(Clan + "ClanPartyMemberItemVM")]
        private sealed class FakePartyMember
        {
            public string Name { get; set; } = string.Empty;
        }

        [StandsFor(Clan + "ClanRoleItemVM")]
        private sealed class FakeRole
        {
            [OnlyInTheFake]
            private readonly FakeParty _party;

            public FakeRole(FakeParty party, string name)
            {
                _party = party;
                Name = name;
            }

            public string Name { get; }

            public bool IsEnabled { get; set; } = true;

            public bool IsNotAssigned { get; set; }

            public FakePartyMember? EffectiveOwner { get; set; }

            public string AssignedMemberEffects { get; set; } = string.Empty;

            public FakeHint DisabledHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public int Toggles { get; private set; }

            [OnlyInTheFake]
            public FakeParty? SelectedAtToggle { get; private set; }

            public void ExecuteToggleRoleSelection()
            {
                Toggles++;
                SelectedAtToggle = _party.Tab.CurrentSelectedParty;
            }
        }

        [StandsFor(Clan + "ClanPartyItemVM")]
        private sealed class FakeParty
        {
            public FakeParty(FakePartiesTab tab, string name)
            {
                Tab = tab;
                Name = name;
            }

            [OnlyInTheFake]
            public FakePartiesTab Tab { get; }

            public string Name { get; }

            public string PartySizeText { get; set; } = "12 / 85";

            public string PartyLocationText { get; set; } = "Near Galend";

            public bool IsInArmy { get; set; }

            public string InArmyText { get; set; } = string.Empty;

            public bool IsDisbanding { get; set; }

            public string DisbandingText { get; set; } = string.Empty;

            public int InfantryCount { get; set; } = 8;

            public int RangedCount { get; set; } = 3;

            public int CavalryCount { get; set; } = 1;

            public int HorseArcherCount { get; set; }

            public bool IsMembersAndRolesVisible { get; set; } = true;

            /// <summary>The game's: more than one hero in the party, its leader and a companion.</summary>
            public bool HasCompanion { get; set; }

            public string RolesText { get; set; } = "Roles";

            public List<FakePartyMember> HeroMembers { get; } = new List<FakePartyMember>();

            public List<FakeRole> Roles { get; } = new List<FakeRole>();

            public bool ShouldPartyHaveExpense { get; set; }

            public FakeExpense? ExpenseItem { get; set; }

            public bool IsAutoRecruitmentVisible { get; set; }

            public string AutoRecruitmentText { get; set; } = "Auto Recruitment";

            public bool AutoRecruitmentValue { get; set; }

            public bool IsChangeLeaderVisible { get; set; } = true;

            public bool IsChangeLeaderEnabled { get; set; } = true;

            public FakeHint ChangeLeaderHint { get; } = new FakeHint { HintText = "Change the party leader" };

            public bool AreCommandControlsVisible { get; set; } = true;

            public bool AreNavalControlsVisible { get; set; }

            public bool CanUseActions { get; set; } = true;

            public FakeHint ActionsDisabledHint { get; } = new FakeHint();

            public bool AllowRaiding { get; set; }

            public string AllowRaidingText { get; set; } = "Allow raiding villages";

            public bool MayJoinOtherArmies { get; set; } = true;

            public string MayJoinOtherArmiesText { get; set; } = "Allow joining other armies";

            public bool DonateTroopsToGarrisons { get; set; }

            public string DonateTroopsToGarrisonsText { get; set; } = "Allow donating troops to garrisons";

            public bool HasFleet { get; set; }

            public string HasFleetText { get; set; } = "Allow naval fleet";

            [OnlyInTheFake]
            public FakeParty? SelectedAtChangeLeader { get; private set; }

            [OnlyInTheFake]
            public int ChangeLeaderCalls { get; private set; }

            public void OnPartySelection() => Tab.CurrentSelectedParty = this;

            public void ExecuteChangeLeader()
            {
                ChangeLeaderCalls++;
                SelectedAtChangeLeader = Tab.CurrentSelectedParty;
            }
        }

        /// <summary>
        /// A party's wage and its limit. The setters do what the game's do: a new limit
        /// rewrites the two texts, and the Unlimited box sets the limit to 2,000 either way.
        /// </summary>
        [StandsFor(Clan + "ClanFinanceExpenseItemVM")]
        private sealed class FakeExpense
        {
            private int _currentWageLimit = 600;
            private bool _isUnlimitedWage;

            public int CurrentWage { get; set; } = 120;

            public int MinWage { get; } = 100;

            public int MaxWage { get; } = 2000;

            public bool IsEnabled { get; set; } = true;

            public string TitleText { get; } = "Party Wage";

            public string CurrentWageLimitText { get; } = "Current Limit";

            public FakeHint WageLimitHint { get; } = new FakeHint
            {
                HintText = "If limit is lower than current wage, party will not recruit troops until wage is reduced to the limit. "
                    + "If limit is higher than current wage, party will keep recruiting.",
            };

            public int CurrentWageLimit
            {
                get => _currentWageLimit;
                set => _currentWageLimit = value;
            }

            public bool IsUnlimitedWage
            {
                get => _isUnlimitedWage;
                set
                {
                    if (value != _isUnlimitedWage)
                    {
                        _isUnlimitedWage = value;
                        _currentWageLimit = 2000;
                    }
                }
            }

            public string CurrentWageLimitValueText => IsUnlimitedWage ? "Unlimited" : CurrentWageLimit.ToString();

            public string CurrentWageOverLimitText => $"{CurrentWage}/{CurrentWageLimitValueText}";
        }

        [StandsFor(Clan + "Categories.ClanPartiesVM")]
        private sealed class FakePartiesTab
        {
            public List<FakeParty> Parties { get; } = new List<FakeParty>();

            public List<FakeParty> Caravans { get; } = new List<FakeParty>();

            public List<FakeParty> Garrisons { get; } = new List<FakeParty>();

            public string PartiesText { get; set; } = "Parties (2 / 3)";

            public string CaravansText { get; set; } = "Caravans (0)";

            public string GarrisonsText { get; set; } = "Garrisons (0)";

            public string CreateNewPartyText { get; set; } = "Create New Party";

            public bool CanCreateNewParty { get; set; } = true;

            public FakeHint CreateNewPartyActionHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public int CreateNewPartyCalls { get; private set; }

            public FakeParty? CurrentSelectedParty { get; set; }

            public void ExecuteCreateNewParty() => CreateNewPartyCalls++;
        }

        [StandsFor(Clan + "ClanLordItemVM")]
        private sealed class FakeLord
        {
            [OnlyInTheFake]
            private readonly FakeMembersTab _tab;

            public FakeLord(FakeMembersTab tab, string name)
            {
                _tab = tab;
                Name = name;
            }

            public string Name { get; }

            public string LocationText { get; set; } = string.Empty;

            public string CurrentActionText { get; set; } = string.Empty;

            public string RelationToMainHeroText { get; set; } = string.Empty;

            public string GovernorOfText { get; set; } = string.Empty;

            public bool IsPregnant { get; set; }

            public FakeHint PregnantHint { get; } = new FakeHint { HintText = "Pregnant" };

            public bool IsTalkVisible { get; set; } = true;

            public bool IsTalkEnabled { get; set; } = true;

            public FakeHint TalkHint { get; } = new FakeHint { HintText = "Start a conversation with this clan member." };

            public bool IsRecallVisible { get; set; }

            public bool IsRecallEnabled { get; set; } = true;

            public FakeHint RecallHint { get; } = new FakeHint();

            public bool CanShowLocationOfHero { get; set; }

            public bool IsFamilyMember { get; set; }

            public List<FakeEncyclopediaSkill> Skills { get; } = new List<FakeEncyclopediaSkill>();

            public List<FakeEncyclopediaTrait> Traits { get; } = new List<FakeEncyclopediaTrait>();

            [OnlyInTheFake]
            public FakeLord? SelectedAtTalk { get; private set; }

            [OnlyInTheFake]
            public int TalkCalls { get; private set; }

            [OnlyInTheFake]
            public int RecallCalls { get; private set; }

            [OnlyInTheFake]
            public List<string> Pressed { get; } = new List<string>();

            public void OnCharacterSelect() => _tab.CurrentSelectedMember = this;

            public void ExecuteTalk()
            {
                TalkCalls++;
                SelectedAtTalk = _tab.CurrentSelectedMember;
            }

            public void ExecuteRecall() => RecallCalls++;

            public void ExecuteShowOnMap() => Pressed.Add($"show on map, {_tab.CurrentSelectedMember?.Name}");

            public void ExecuteRename() => Pressed.Add($"rename, {_tab.CurrentSelectedMember?.Name}");
        }

        [StandsFor(Clan + "Categories.ClanMembersVM")]
        private sealed class FakeMembersTab
        {
            public List<FakeLord> Family { get; } = new List<FakeLord>();

            public List<FakeLord> Companions { get; } = new List<FakeLord>();

            public string FamilyText { get; set; } = "Family (2)";

            public string CompanionsText { get; set; } = "Companions (1 / 3)";

            public string TraitsText { get; set; } = "Traits";

            public string SkillsText { get; set; } = "Skills";

            public FakeLord? CurrentSelectedMember { get; set; }
        }

        /// <summary>A workshop's or an alley's stat.</summary>
        [StandsFor(Collection + "SelectableItemPropertyVM")]
        private sealed class FakeStat
        {
            public FakeStat(string name, string value, bool isWarning = false)
            {
                Name = name;
                Value = value;
                IsWarning = isWarning;
            }

            public string Name { get; }

            public string Value { get; }

            /// <summary>The game's: a halted workshop, or its capital below the low limit.</summary>
            public bool IsWarning { get; }
        }

        /// <summary>A fief's profit line: its value as the game writes it, with its sign ("+0;-#").</summary>
        [StandsFor(Collection + "ProfitItemPropertyVM")]
        private sealed class FakeProfit
        {
            public FakeProfit(string name, string valueString)
            {
                Name = name;
                ValueString = valueString;
            }

            public string Name { get; }

            public string ValueString { get; }
        }

        [StandsFor(Clan + "ClanSettlementItemVM")]
        private sealed class FakeFief
        {
            [OnlyInTheFake]
            private readonly FakeFiefsTab _tab;

            public FakeFief(FakeFiefsTab tab, string name)
            {
                _tab = tab;
                Name = name;
            }

            public string Name { get; }

            public bool HasGovernor { get; set; }

            public FakeHeroVM? Governor { get; set; }

            public List<FakeFiefStat> ItemProperties { get; } = new List<FakeFiefStat>();

            public List<FakeProfit> ProfitItemProperties { get; } = new List<FakeProfit>();

            public FakeProfit TotalProfit { get; set; } = new FakeProfit("Profit", "+0");

            public string VillagesText { get; set; } = "Villages";

            public List<FakeFief> VillagesOwned { get; } = new List<FakeFief>();

            public string NotablesText { get; set; } = "From Notables";

            public List<FakeHeroVM> Notables { get; } = new List<FakeHeroVM>();

            public string MembersText { get; set; } = "Members";

            public List<FakeHeroVM> Members { get; } = new List<FakeHeroVM>();

            public bool IsSendMembersEnabled { get; set; } = true;

            public FakeHint SendMembersHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public FakeFief? SelectedAtSend { get; private set; }

            public void OnSettlementSelection() => _tab.CurrentSelectedFief = this;

            public void ExecuteSendMembers() => SelectedAtSend = _tab.CurrentSelectedFief;
        }

        [StandsFor(Clan + "Categories.ClanFiefsVM")]
        private sealed class FakeFiefsTab
        {
            public List<FakeFief> Settlements { get; } = new List<FakeFief>();

            public List<FakeFief> Castles { get; } = new List<FakeFief>();

            public string TownsText { get; set; } = "Towns (0)";

            public string CastlesText { get; set; } = "Castles (0)";

            public string GovernorText { get; set; } = "Governor";

            public string NoGovernorText { get; set; } = "No Governor";

            public string ProfitText { get; set; } = "Profit";

            public string GovernorActionText { get; set; } = "Assign Governor";

            public bool CanChangeGovernorOfCurrentFief { get; set; } = true;

            public FakeHint GovernorActionHint { get; } = new FakeHint();

            public FakeFief? CurrentSelectedFief { get; set; }

            [OnlyInTheFake]
            public FakeFief? SelectedAtAssign { get; private set; }

            public void ExecuteAssignGovernor() => SelectedAtAssign = CurrentSelectedFief;
        }

        [StandsFor(Clan + "ClanFinance.ClanFinanceWorkshopItemVM")]
        private sealed class FakeWorkshop
        {
            [OnlyInTheFake]
            private readonly FakeIncomeTab _tab;

            public FakeWorkshop(FakeIncomeTab tab, string name, string location, string incomeValueText)
            {
                _tab = tab;
                Name = name;
                Location = location;
                IncomeValueText = incomeValueText;
            }

            public string Name { get; }

            public string Location { get; }

            public string IncomeValueText { get; }

            public List<FakeStat> ItemProperties { get; } = new List<FakeStat>();

            public string InputsText { get; } = "Inputs";

            public string InputProducts { get; set; } = string.Empty;

            public string OutputsText { get; } = "Outputs";

            public string OutputProducts { get; set; } = string.Empty;

            public int WarehouseInputAmount { get; set; }

            public int WarehouseOutputAmount { get; set; }

            public string UseWarehouseAsInputText { get; } = "Get Input from the Warehouse";

            public bool ReceiveInputFromWarehouse { get; set; }

            public string StoreOutputPercentageText { get; } = "Store Outputs in the Warehouse";

            public FakeSelector WarehousePercentageSelector { get; } = new FakeSelector(0, "0%", "25%", "50%", "75%", "100%");

            public string WarehouseCapacityText { get; } = "Warehouse Capacity";

            public string WarehouseCapacityValue { get; set; } = string.Empty;

            public FakeHint ManageWorkshopHint { get; } = new FakeHint { HintText = "Manage Workshop" };

            [OnlyInTheFake]
            public FakeWorkshop? SelectedAtManage { get; private set; }

            public void OnIncomeSelection() => _tab.CurrentSelectedIncome = this;

            public void ExecuteToggleWarehouseUsage() => ReceiveInputFromWarehouse = !ReceiveInputFromWarehouse;

            public void ExecuteManageWorkshop() => SelectedAtManage = _tab.CurrentSelectedIncome;
        }

        [StandsFor(Clan + "ClanFinance.ClanFinanceAlleyItemVM")]
        private sealed class FakeAlley
        {
            [OnlyInTheFake]
            private readonly FakeIncomeTab _tab;

            public FakeAlley(FakeIncomeTab tab, string name, string location, string incomeText)
            {
                _tab = tab;
                Name = name;
                Location = location;
                IncomeText = incomeText;
            }

            public string Name { get; }

            public string Location { get; }

            public string IncomeText { get; }

            public List<FakeStat> ItemProperties { get; } = new List<FakeStat>();

            [OnlyInTheFake]
            public FakeAlley? SelectedAtManage { get; private set; }

            public void OnIncomeSelection() => _tab.CurrentSelectedAlley = this;

            public void ExecuteManageAlley() => SelectedAtManage = _tab.CurrentSelectedAlley;
        }

        [StandsFor(Clan + "Supporters.ClanSupporterItemVM")]
        private sealed class FakeSupporter
        {
            public FakeSupporter(string name)
            {
                Hero = new FakeHeroVM { NameText = name };
            }

            public FakeHeroVM Hero { get; }
        }

        /// <summary>
        /// The notables of one power rank who support the clan. The texts are made as the
        /// game's Refresh makes them, influence icon and all; speech drops the icon.
        /// </summary>
        [StandsFor(Clan + "Supporters.ClanSupporterGroupVM")]
        private sealed class FakeSupporterGroup
        {
            [OnlyInTheFake]
            private readonly FakeIncomeTab _tab;

            public FakeSupporterGroup(FakeIncomeTab tab, string rank, string bonus, string total, params string[] names)
            {
                _tab = tab;
                Supporters = names.Select(name => new FakeSupporter(name)).ToList();
                Name = $"{rank} ({names.Length})";
                TitleText = $"{rank} Supporters ({names.Length})";
                TotalInfluence = $"+{total}{InfluenceIcon}";
                InfluenceBonusDescription = $"Each {rank} supporter provides {bonus}{InfluenceIcon} per day.";
            }

            public string Name { get; }

            public string TitleText { get; }

            public string TotalInfluence { get; }

            public string InfluenceBonusDescription { get; }

            public List<FakeSupporter> Supporters { get; }

            public void ExecuteSelect() => _tab.CurrentSelectedSupporterGroup = this;
        }

        [StandsFor(Clan + "Categories.ClanIncomeVM")]
        private sealed class FakeIncomeTab
        {
            public List<FakeWorkshop> Incomes { get; } = new List<FakeWorkshop>();

            public List<FakeSupporterGroup> SupporterGroups { get; } = new List<FakeSupporterGroup>();

            public List<FakeAlley> Alleys { get; } = new List<FakeAlley>();

            public string WorkshopText { get; set; } = "Workshops (0 / 1)";

            public string SupportersText { get; set; } = "Supporters (0)";

            public string AlleysText { get; set; } = "Alleys (0)";

            public FakeWorkshop? CurrentSelectedIncome { get; set; }

            public FakeAlley? CurrentSelectedAlley { get; set; }

            public FakeSupporterGroup? CurrentSelectedSupporterGroup { get; set; }
        }

        /// <summary>The clan screen, with the game's own labels; Expenses keeps the game's trailing space.</summary>
        [StandsFor(Clan + "ClanManagementVM")]
        private sealed class FakeClan
        {
            public string Name { get; set; } = "dey Polmarc";

            public FakeCardPopup CardSelectionPopup { get; } = new FakeCardPopup();

            public FakeHeroVM Leader { get; } = new FakeHeroVM { NameText = "Polmarc" };

            public string CurrentRenownText { get; set; } = "Clan Tier: 2 ";

            public int CurrentTier { get; set; } = 2;

            public int CurrentRenown { get; set; } = 350;

            public int NextTierRenown { get; set; } = 600;

            public bool IsRenownProgressComplete { get; set; }

            public string FinanceText { get; set; } = "Finance";

            public string CurrentGoldText { get; set; } = "Denars";

            public int CurrentGold { get; set; } = 5230;

            public string TotalIncomeText { get; set; } = "Total Income";

            public int TotalIncome { get; set; } = 412;

            public string TotalExpensesText { get; set; } = "Total Expenses ";

            public int TotalExpenses { get; set; } = -188;

            public string DailyChangeText { get; set; } = "Daily Change";

            public int DailyChange { get; set; } = 224;

            public string ExpectedGoldText { get; set; } = "Expected";

            public int ExpectedGold { get; set; } = 5454;

            public string MembersText { get; set; } = "Members";

            public string PartiesText { get; set; } = "Parties";

            public string FiefsText { get; set; } = "Fiefs";

            public string IncomeText { get; set; } = "Other";

            public FakeMembersTab ClanMembers { get; } = new FakeMembersTab();

            public FakePartiesTab ClanParties { get; } = new FakePartiesTab();

            public FakeFiefsTab ClanFiefs { get; } = new FakeFiefsTab();

            public FakeIncomeTab ClanIncome { get; } = new FakeIncomeTab();
        }

        [StandsFor(Clan + "ClanCardSelectionPopupItemPropertyVM")]
        private sealed class FakeCardProperty
        {
            public string Title { get; set; } = string.Empty;

            public string Value { get; set; } = string.Empty;
        }

        [StandsFor(Clan + "ClanCardSelectionPopupItemVM")]
        private sealed class FakeCard
        {
            public string Title { get; set; } = string.Empty;

            public string SpecialAction { get; set; } = string.Empty;

            public bool IsSpecialActionItem { get; set; }

            public string SpriteType { get; set; } = "None";

            public string SpriteName { get; set; } = string.Empty;

            public string SpriteLabel { get; set; } = string.Empty;

            public List<FakeCardProperty> Properties { get; } = new List<FakeCardProperty>();

            public bool IsDisabled { get; set; }

            public bool IsSelected { get; set; }

            public FakeHint DisabledHint { get; } = new FakeHint();

            [OnlyInTheFake]
            public int Selections { get; private set; }

            public void ExecuteSelect()
            {
                Selections++;
                IsSelected = true;
            }
        }

        [StandsFor(Clan + "ClanCardSelectionPopupVM")]
        private sealed class FakeCardPopup
        {
            public bool IsVisible { get; set; }

            public string Title { get; set; } = "Assign as Surgeon";

            public List<FakeCard> Items { get; } = new List<FakeCard>();

            public bool IsDoneEnabled { get; set; }

            public string DoneLbl => "Done";

            public FakeHint DisabledHint { get; } = new FakeHint("You must choose an item");
        }

        /// <summary>The icon the game puts after an amount of influence (read from the game's code, v1.5.7).</summary>
        private const string InfluenceIcon = "<img src=\"General\\Icons\\Influence@2x\" extend=\"5\">";

        private static int IndexOf(ListSource source, string start)
        {
            int found = TryIndexOf(source, start);
            if (found < 0)
            {
                throw new Xunit.Sdk.XunitException($"No row starts with '{start}'.");
            }

            return found;
        }

        private static int TryIndexOf(ListSource source, string start)
        {
            for (int i = 0; i < source.Count(); i++)
            {
                if (source.TextAt(i).StartsWith(start, System.StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Every row as speech gets it: through the sanitizer, which drops a picture's or a link's tags.</summary>
        /// <summary>
        /// Right on the row starting with <paramref name="start"/>: opens its panel, then asks
        /// where the cursor stands, as the coordinator does after every rebuild.
        /// </summary>
        private static string Open(ListSource source, string start)
        {
            int row = IndexOf(source, start);
            string announced = source.AdjustAt!(row, +1)!;
            Assert.Equal(-1, source.FocusIndexAfterRebuild!(row));
            return announced;
        }

        private static (FakeClan Clan, FakeParty Main, FakeParty Other, FakeRole Surgeon, FakeRole Scout) PartyClan()
        {
            var clan = new FakeClan();
            var main = new FakeParty(clan.ClanParties, "Polmarc's Party");
            var other = new FakeParty(clan.ClanParties, "Gudra's Party");
            clan.ClanParties.Parties.Add(main);
            clan.ClanParties.Parties.Add(other);
            main.HeroMembers.Add(new FakePartyMember { Name = "Polmarc" });
            main.HeroMembers.Add(new FakePartyMember { Name = "Ellea" });
            main.HasCompanion = true;
            var surgeon = new FakeRole(main, "Surgeon")
            {
                IsNotAssigned = true,
                EffectiveOwner = new FakePartyMember { Name = "Polmarc" },
                AssignedMemberEffects = "+1% healing rate\n",
            };
            var scout = new FakeRole(main, "Scout")
            {
                EffectiveOwner = new FakePartyMember { Name = "Ellea" },
                AssignedMemberEffects = "+6% spotting range\n+2 track detection\n",
            };
            main.Roles.Add(surgeon);
            main.Roles.Add(scout);
            clan.ClanParties.CurrentSelectedParty = other; // the game remembers the last selection
            return (clan, main, other, surgeon, scout);
        }

        private static FakeLord Gudra(FakeClan clan)
        {
            var gudra = new FakeLord(clan.ClanMembers, "Gudra")
            {
                LocationText = "In your party",
                CurrentActionText = "In your party",
                RelationToMainHeroText = "Companion of Polmarc",
            };
            gudra.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1, "Merciful", "An aversion to suffering."));
            gudra.Skills.Add(new FakeEncyclopediaSkill("OneHanded", "One Handed", 25));
            gudra.Skills.Add(new FakeEncyclopediaSkill("Crafting", "Smithing", 40));
            gudra.Skills.Add(new FakeEncyclopediaSkill("Medicine", "Medicine", 62));
            clan.ClanMembers.Companions.Add(gudra);
            return gudra;
        }

        /// <summary>
        /// A garrison as the game lists it: no leader hero, so its size is its men over its
        /// men; no roles, no command switches, no Change leader; the wage with its limit and
        /// the auto recruitment box (read from the game's code, v1.5.7).
        /// </summary>
        private static (FakeClan Clan, FakeParty Garrison, FakeExpense Wage) Garrison()
        {
            var clan = new FakeClan();
            var (garrison, wage) = AddGarrison(clan);
            return (clan, garrison, wage);
        }

        private static (FakeParty Garrison, FakeExpense Wage) AddGarrison(FakeClan clan)
        {
            var wage = new FakeExpense();
            var garrison = new FakeParty(clan.ClanParties, "Garrison of Galend")
            {
                PartySizeText = "84 / 84",
                PartyLocationText = "Galend",
                InfantryCount = 50,
                RangedCount = 30,
                CavalryCount = 4,
                IsMembersAndRolesVisible = false,
                AreCommandControlsVisible = false,
                IsChangeLeaderVisible = false,
                IsAutoRecruitmentVisible = true,
                ShouldPartyHaveExpense = true,
                ExpenseItem = wage,
            };
            clan.ClanParties.Garrisons.Add(garrison);
            clan.ClanParties.GarrisonsText = "Garrisons (1)";
            return (garrison, wage);
        }

        /// <summary>
        /// The player's sister, who governs Galend: the game links the town's name in her
        /// governorship, and the main hero's own row has no activity and no Talk button.
        /// </summary>
        private static FakeLord AddSister(FakeClan clan)
        {
            var player = new FakeLord(clan.ClanMembers, "Polmarc") { IsTalkVisible = false, IsFamilyMember = true };
            var ira = new FakeLord(clan.ClanMembers, "Ira")
            {
                LocationText = "Governing at Galend",
                CurrentActionText = "Governing at Galend",
                RelationToMainHeroText = "Sister of Polmarc",
                GovernorOfText = "Governor of " + GalendLink,
                IsTalkVisible = false,
                CanShowLocationOfHero = true,
                IsFamilyMember = true,
            };
            ira.Skills.Add(new FakeEncyclopediaSkill("Steward", "Steward", 120));
            clan.ClanMembers.Family.Add(player);
            clan.ClanMembers.Family.Add(ira);
            return ira;
        }

        /// <summary>Galend, governed by Ira, with its profit lines, its village, two notables and Ira there.</summary>
        private static FakeFief AddGalend(FakeClan clan)
        {
            var galend = new FakeFief(clan.ClanFiefs, "Galend")
            {
                HasGovernor = true,
                Governor = new FakeHeroVM { NameText = "Ira" },
                TotalProfit = new FakeProfit("Profit", "+310"),
            };
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Prosperity", Value = "3500", ChangeAmount = 2 });
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Loyalty", Value = "54", ChangeAmount = -1 });
            galend.ProfitItemProperties.Add(new FakeProfit("Taxes", "+250"));
            galend.ProfitItemProperties.Add(new FakeProfit("Tariffs", "+100"));
            galend.ProfitItemProperties.Add(new FakeProfit("Garrison Wages", "-40"));
            galend.VillagesOwned.Add(new FakeFief(clan.ClanFiefs, "Furbec"));
            galend.Notables.Add(new FakeHeroVM { NameText = "Bertold" });
            galend.Notables.Add(new FakeHeroVM { NameText = "Gisela" });
            galend.Members.Add(new FakeHeroVM { NameText = "Ira" });
            clan.ClanFiefs.Settlements.Add(galend);
            clan.ClanFiefs.TownsText = "Towns (1)";
            return galend;
        }

        /// <summary>A brewery in Galend, as the game fills its panel: status, capital, wage, goods, warehouse.</summary>
        private static FakeWorkshop AddBrewery(FakeClan clan)
        {
            var brewery = new FakeWorkshop(clan.ClanIncome, "Brewery", "Galend", "+ 85")
            {
                InputProducts = "Grain",
                OutputProducts = "Beer",
                WarehouseCapacityValue = "12 / 6000",
                WarehouseInputAmount = 12,
            };
            brewery.ItemProperties.Add(new FakeStat("Status", "Running"));
            brewery.ItemProperties.Add(new FakeStat("Current Capital", "10000"));
            brewery.ItemProperties.Add(new FakeStat("Daily Wage", "100"));
            clan.ClanIncome.Incomes.Add(brewery);
            clan.ClanIncome.WorkshopText = "Workshops (1 / 1)";
            return brewery;
        }

        /// <summary>Two influential notables of Galend who support the clan, 0.10 influence a day each.</summary>
        private static FakeSupporterGroup AddSupporters(FakeClan clan)
        {
            var group = new FakeSupporterGroup(clan.ClanIncome, "Influential", "0.10", "0.20", "Bertold", "Gisela");
            clan.ClanIncome.SupporterGroups.Add(group);
            clan.ClanIncome.SupportersText = "Supporters (2)";
            return group;
        }

        /// <summary>Galend's Backstreet, with the stats the game lists for an alley, coin and crime icons and all.</summary>
        private static FakeAlley AddBackstreet(FakeClan clan)
        {
            var alley = new FakeAlley(clan.ClanIncome, "Backstreet", "Galend", "+40");
            alley.ItemProperties.Add(new FakeStat("Location", "Galend"));
            alley.ItemProperties.Add(new FakeStat("Troops", "3"));
            alley.ItemProperties.Add(new FakeStat("Income", "40" + GoldIcon));
            alley.ItemProperties.Add(new FakeStat("Criminal Rating", "0 (+0.5)" + CrimeIcon));
            clan.ClanIncome.Alleys.Add(alley);
            clan.ClanIncome.AlleysText = "Alleys (1)";
            return alley;
        }

        /// <summary>A clan with an entry in every part of the screen.</summary>
        private static FakeClan Everything()
        {
            var (clan, _, _, _, _) = PartyClan();
            AddSister(clan);
            Gudra(clan);
            AddGarrison(clan);
            AddGalend(clan);
            AddBrewery(clan);
            AddSupporters(clan);
            AddBackstreet(clan);
            return clan;
        }

        /// <summary>The icon the game puts after an amount of gold (read from the game's code, v1.5.7).</summary>
        private const string GoldIcon = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";

        /// <summary>The icon the game puts after an alley's criminal rating (read from the game's code, v1.5.7).</summary>
        private const string CrimeIcon = "<img src=\"SPGeneral\\MapOverlay\\Settlement\\icon_crime\" extend=\"12\">";

        /// <summary>A town's name as the game links it in a text (read from the game's code, v1.5.7).</summary>
        private const string GalendLink = "<a style=\"Link.Settlement\" href=\"event:Settlement-town_V5\"><b>Galend</b></a>";

        /// <summary>
        /// What the game does to a party's controls while the map's actions are locked, as
        /// while the player is a prisoner: CanUseActions goes off, the wage controls go off
        /// with it, and the reason goes into the hints (read from the game's code, v1.5.7).
        /// </summary>
        private static void LockActions(FakeParty party)
        {
            party.CanUseActions = false;
            party.ActionsDisabledHint.HintText = Imprisoned;
            if (party.ExpenseItem != null)
            {
                party.ExpenseItem.IsEnabled = false;
                party.ExpenseItem.WageLimitHint.HintText = Imprisoned;
            }
        }

        /// <summary>The game's reason while the player is a prisoner (read from the game's strings, v1.5.7).</summary>
        private const string Imprisoned = "You cannot perform this action while you are imprisoned.";

        [Fact]
        public void TopRowsMirrorTheSightedLeftLists_AndTheRolesLiveInThePartyPanel()
        {
            var (clan, _, _, _, _) = PartyClan();
            Gudra(clan);
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Gudra, In your party", source.TextAt(IndexOf(source, "Gudra")));
            Assert.Equal("Polmarc's Party, 12 / 85, Near Galend", source.TextAt(IndexOf(source, "Polmarc's Party")));
            Assert.Equal(-1, TryIndexOf(source, "Surgeon"));
        }

        /// <summary>
        /// Round 95 (the user's design): the clan list's headings say so and are where
        /// the heading key stops; a row with a panel behind Right reads "submenu".
        /// </summary>
        [Fact]
        public void HeadingsAndRowsWithPanelsAreMarked()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Finance")));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Parties")));
            Assert.Equal(RowMarks.Submenu, source.MarksAt!(IndexOf(source, "Polmarc's Party")));
            Assert.Equal(RowMarks.None, source.MarksAt!(IndexOf(source, "Renown")));

            Open(source, "Polmarc's Party");
            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Roles")));
            Assert.Equal(RowMarks.None, source.MarksAt!(IndexOf(source, "Scout")));
        }

        [Fact]
        public void BrowsingARowSelectsItInTheGame()
        {
            var (clan, main, _, _, _) = PartyClan();
            var gudra = Gudra(clan);
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            source.FocusAt!(IndexOf(source, "Polmarc's Party"));
            source.FocusAt!(IndexOf(source, "Gudra"));

            Assert.Same(main, clan.ClanParties.CurrentSelectedParty);
            Assert.Same(gudra, clan.ClanMembers.CurrentSelectedMember);
        }

        [Fact]
        public void RightOpensTheRowsPanel_AndLeftReturnsToThatRow()
        {
            var (clan, main, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            int partyRow = IndexOf(source, "Polmarc's Party");

            Assert.Equal("Polmarc's Party. Left goes back.", source.AdjustAt!(partyRow, +1));
            Assert.Same(main, clan.ClanParties.CurrentSelectedParty);
            Assert.Equal("Polmarc's Party, 12 / 85", source.TextAt(0));

            Assert.Equal(string.Empty, source.AdjustAt!(1, -1));
            Assert.Equal(partyRow, source.FocusIndexAfterRebuild!(1));
            Assert.Equal("Polmarc's Party, 12 / 85, Near Galend", source.TextAt(partyRow));
        }

        [Fact]
        public void LeftAtThePanelHeaderAlsoGoesBack()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");

            Assert.Equal(string.Empty, source.AdjustAt!(-1, -1));
            Assert.Equal("Polmarc's Party, 12 / 85, Near Galend", source.TextAt(source.FocusIndexAfterRebuild!(-1)));
        }

        [Fact]
        public void ARightPressThatOpensNothing_KeepsTheCursorWhereItWas()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");
            int scout = IndexOf(source, "Scout");

            Assert.Equal("Space opens the candidates for this role.", source.AdjustAt!(scout, +1));
            Assert.Equal(scout, source.FocusIndexAfterRebuild!(scout));
        }

        [Fact]
        public void ThePartyPanelReadsTheRightPanel()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");

            Assert.Equal(
                new[]
                {
                    "Polmarc's Party, 12 / 85",
                    "Infantry 8, Ranged 3, Cavalry 1, Horse archers 0",
                    "Roles",
                    // Q4: the screen shows each role's holder, and their effects only on
                    // the candidate cards, though the game fills them on the role too.
                    "Surgeon: not assigned, Polmarc by default",
                    "Scout: Ellea",
                    "Allow joining other armies: on",
                    "Allow raiding villages: off",
                    "Allow donating troops to garrisons: off",
                    // The button stands at the foot of the leader's figure, low on the panel's
                    // left, beside the column of rows (the layout of game version 1.5.7).
                    "Change leader",
                },
                Spoken(source));
        }

        /// <summary>
        /// The game fills a party's roles whenever it shows members and roles, but the screen
        /// shows them only while a companion is in the party (HasCompanion in the
        /// ClanPartiesRightPanel prefab, game version 1.5.7): a party whose only hero is its
        /// leader reads no roles.
        /// </summary>
        [Fact]
        public void APartyWhoseOnlyHeroIsItsLeaderReadsNoRoles_AsTheScreenHidesThem()
        {
            var (clan, _, other, _, _) = PartyClan();
            other.HeroMembers.Add(new FakePartyMember { Name = "Gudra" });
            other.Roles.Add(new FakeRole(other, "Quartermaster") { EffectiveOwner = new FakePartyMember { Name = "Gudra" } });
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Gudra's Party");

            Assert.Equal(
                new[]
                {
                    "Gudra's Party, 12 / 85",
                    "Infantry 8, Ranged 3, Cavalry 1, Horse archers 0",
                    "Allow joining other armies: on",
                    "Allow raiding villages: off",
                    "Allow donating troops to garrisons: off",
                    "Change leader",
                },
                Spoken(source));

            other.HasCompanion = true;
            Assert.Equal("Quartermaster: Gudra", source.TextAt(IndexOf(source, "Roles") + 1));
        }

        [Fact]
        public void SpaceOnARoleRow_SelectsItsPartyFirst_ThenOpensTheGameCandidates()
        {
            var (clan, main, other, surgeon, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");
            clan.ClanParties.CurrentSelectedParty = other; // something else took the selection meanwhile

            new ListNavigator(source).Activate(IndexOf(source, "Surgeon"));

            Assert.Equal(1, surgeon.Toggles);
            Assert.Same(main, surgeon.SelectedAtToggle);
        }

        /// <summary>
        /// Round 91, the user's ask: Enter in the role popup should say who was assigned.
        /// The role row answers from the game's state AFTER the popup closed (the game
        /// refreshes the role as it assigns), so the words match what actually happened.
        /// </summary>
        [Fact]
        public void ARoleRowSaysWhoHoldsItNow_ForTheCloseOfItsCandidatePopup()
        {
            var (clan, _, _, surgeon, scout) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");

            Assert.Equal("Ellea assigned as Scout.", source.PopupOutcomeAt!(IndexOf(source, "Scout")));
            Assert.Equal("Surgeon: not assigned, Polmarc by default.", source.PopupOutcomeAt!(IndexOf(source, "Surgeon")));

            surgeon.IsNotAssigned = false;
            surgeon.EffectiveOwner = new FakePartyMember { Name = "Ellea" };
            Assert.Equal("Ellea assigned as Surgeon.", source.PopupOutcomeAt!(IndexOf(source, "Surgeon")));

            scout.EffectiveOwner = null;
            Assert.Equal("Scout: not assigned.", source.PopupOutcomeAt!(IndexOf(source, "Scout")));
            Assert.Null(source.PopupOutcomeAt!(IndexOf(source, "Change leader")));
        }

        [Fact]
        public void ADisabledRoleRowSpeaksTheGameReason_RightPointsToSpace_AndLeftGoesBack()
        {
            var (clan, _, _, surgeon, scout) = PartyClan();
            surgeon.IsEnabled = false;
            surgeon.DisabledHint.HintText = "This role cannot be assigned right now.";
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");

            int surgeonRow = IndexOf(source, "Surgeon");
            Assert.True(source.IsDisabledAt(surgeonRow));
            Assert.Equal("This role cannot be assigned right now.", source.DisabledReasonAt!(surgeonRow));
            Assert.Equal("This role cannot be assigned right now.", source.AdjustAt!(surgeonRow, +1));
            Assert.Equal("Space opens the candidates for this role.", source.AdjustAt!(IndexOf(source, "Scout"), +1));
            Assert.Equal(string.Empty, source.AdjustAt!(IndexOf(source, "Scout"), -1));
            Assert.Equal(0, scout.Toggles);
        }

        [Fact]
        public void APartySwitchToggles_AndSpeaksItsNewState_UnlessTheGameLocksTheActions()
        {
            var (clan, main, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Polmarc's Party");
            int raiding = IndexOf(source, "Allow raiding villages");

            Assert.Equal("Allow raiding villages: on", source.ActivateForResultAt!(raiding));
            Assert.True(main.AllowRaiding);

            main.CanUseActions = false;
            main.ActionsDisabledHint.HintText = "You cannot do this while in a siege.";
            Assert.True(source.IsDisabledAt(raiding));
            Assert.Equal("You cannot do this while in a siege.", source.DisabledReasonAt!(raiding));
        }

        /// <summary>
        /// The game greys a garrison's auto recruitment box out with the rest of the party's
        /// actions (the ClanPartiesRightPanel prefab binds it to CanUseActions, v1.5.7).
        /// </summary>
        [Fact]
        public void AGarrisonsAutoRecruitmentToggles_UnlessTheGameLocksThePartysActions()
        {
            var (clan, garrison, _) = Garrison();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Garrison of Galend");
            int recruitment = IndexOf(source, "Auto Recruitment");

            Assert.False(source.IsDisabledAt(recruitment));
            Assert.Equal("Auto Recruitment: on", source.ActivateForResultAt!(recruitment));
            Assert.True(garrison.AutoRecruitmentValue);

            LockActions(garrison);
            Assert.True(source.IsDisabledAt(recruitment));
            Assert.Equal(Imprisoned, source.DisabledReasonAt!(recruitment));
        }

        /// <summary>
        /// The limit is a slider on the screen: held, Left and Right go on along it (round 149).
        /// On every other row of the panel Left goes back, which is a press.
        /// </summary>
        [Fact]
        public void TheWageLimitGoesOnWhileHeld_AndNoOtherRowOfItsPanel()
        {
            ListSource source = KnownScreens.CreateClanSource(Garrison().Clan, Log)!;
            Open(source, "Garrison of Galend");

            Assert.Equal(new[] { Spoken(source)[IndexOf(source, "Current Limit")] }, RowsThatGoOn(source));
        }

        /// <summary>
        /// The game greys the wage limit's slider and its Unlimited box out while the
        /// party's actions are locked (both bound to the wage item's IsEnabled, v1.5.7).
        /// On this row Left and Right move the limit, so while it is locked both say why
        /// and leave the limit where it was.
        /// </summary>
        [Fact]
        public void AWageLimitTheGameLocks_SaysTheGameReason_AndNeitherArrowMovesIt()
        {
            var (clan, garrison, wage) = Garrison();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Garrison of Galend");
            int limit = IndexOf(source, "Current Limit");
            Assert.False(source.IsDisabledAt(limit));

            LockActions(garrison);

            Assert.True(source.IsDisabledAt(limit));
            Assert.Equal(Imprisoned, source.DisabledReasonAt!(limit));
            Assert.Equal(Imprisoned, source.AdjustAt!(limit, +1));
            Assert.Equal(Imprisoned, source.AdjustAt!(limit, -1));
            Assert.Equal(600, wage.CurrentWageLimit);
            Assert.False(wage.IsUnlimitedWage);
        }

        [Fact]
        public void ChangeLeaderInThePanel_SelectsThePartyFirst()
        {
            var (clan, _, other, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Gudra's Party");
            clan.ClanParties.CurrentSelectedParty = null;

            new ListNavigator(source).Activate(IndexOf(source, "Change leader"));

            Assert.Same(other, other.SelectedAtChangeLeader);
        }

        [Fact]
        public void TheMemberPanelReadsTheRightPanel_AndOffersOnlyTheButtonsTheGameShows()
        {
            var clan = new FakeClan();
            var gudra = Gudra(clan);
            gudra.IsRecallVisible = true;
            gudra.IsRecallEnabled = false;
            gudra.RecallHint.HintText = "She is already on her way.";
            gudra.CanShowLocationOfHero = true;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Gudra. Left goes back.", Open(source, "Gudra"));
            Assert.Equal(
                new[]
                {
                    "Gudra, Companion of Polmarc",
                    "In your party",
                    "Talk",
                    "Recall to your party",
                    "Show on map",
                    "Traits",
                    "Mercy 1. Merciful. An aversion to suffering",
                    "Skills",
                    "One Handed 25",
                    "Smithing 40",
                    "Medicine 62",
                },
                Spoken(source));

            int recall = IndexOf(source, "Recall to your party");
            Assert.True(source.IsDisabledAt(recall));
            Assert.Equal("She is already on her way.", source.DisabledReasonAt!(recall));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Mercy 1. Merciful. An aversion to suffering")));
        }

        [Fact]
        public void TalkInTheMemberPanel_SelectsThemFirst()
        {
            var clan = new FakeClan();
            var aunt = new FakeLord(clan.ClanMembers, "Aunt Ira");
            var gudra = Gudra(clan);
            clan.ClanMembers.Family.Add(aunt);
            clan.ClanMembers.CurrentSelectedMember = aunt;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Gudra");
            clan.ClanMembers.CurrentSelectedMember = aunt;

            new ListNavigator(source).Activate(IndexOf(source, "Talk"));

            Assert.Same(gudra, gudra.SelectedAtTalk);
        }

        [Fact]
        public void TheFiefPanelReadsTheGovernorAndProperties_AndAssignsAGovernorForThatFief()
        {
            var clan = new FakeClan();
            var galend = new FakeFief(clan.ClanFiefs, "Galend");
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Prosperity", Value = "3500", ChangeAmount = 2 });
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Loyalty", Value = "54", ChangeAmount = -1 });
            var other = new FakeFief(clan.ClanFiefs, "Ocs Hall") { HasGovernor = true, Governor = new FakeHeroVM { NameText = "Ellea" } };
            clan.ClanFiefs.Settlements.Add(galend);
            clan.ClanFiefs.Castles.Add(other);
            clan.ClanFiefs.CurrentSelectedFief = other;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Open(source, "Galend");
            Assert.Same(galend, clan.ClanFiefs.CurrentSelectedFief);
            Assert.Equal("Governor: No Governor", source.TextAt(IndexOf(source, "Governor")));
            Assert.Equal("Prosperity: 3500 (+2)", source.TextAt(IndexOf(source, "Prosperity")));
            Assert.Equal("Loyalty: 54 (-1)", source.TextAt(IndexOf(source, "Loyalty")));

            clan.ClanFiefs.CurrentSelectedFief = other;
            new ListNavigator(source).Activate(IndexOf(source, "Assign Governor"));
            Assert.Same(galend, clan.ClanFiefs.SelectedAtAssign);

            clan.ClanFiefs.CanChangeGovernorOfCurrentFief = false;
            clan.ClanFiefs.GovernorActionHint.HintText = "No one in your clan can govern it.";
            int assign = IndexOf(source, "Assign Governor");
            Assert.True(source.IsDisabledAt(assign));
            Assert.Equal("No one in your clan can govern it.", source.DisabledReasonAt!(assign));
        }

        [Fact]
        public void CreateNewPartyIsARowOfThePartiesTab()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            int create = IndexOf(source, "Create New Party");

            Assert.True(create > IndexOf(source, "Gudra's Party"));
            new ListNavigator(source).Activate(create);
            Assert.Equal(1, clan.ClanParties.CreateNewPartyCalls);

            clan.ClanParties.CanCreateNewParty = false;
            clan.ClanParties.CreateNewPartyActionHint.HintText = "You have no companions to lead a party.";
            Assert.True(source.IsDisabledAt(create));
            Assert.Equal("You have no companions to lead a party.", source.DisabledReasonAt!(create));
        }

        [Fact]
        public void SpaceOnAPartySelectsIt_BeforeTheLeaderChoiceOpens()
        {
            var (clan, main, other, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Assert.Same(other, clan.ClanParties.CurrentSelectedParty);

            new ListNavigator(source).Activate(IndexOf(source, "Polmarc's Party"));

            Assert.Same(main, main.SelectedAtChangeLeader);
        }

        [Fact]
        public void SpaceOnAMemberSelectsThem_BeforeTalking()
        {
            var clan = new FakeClan();
            var aunt = new FakeLord(clan.ClanMembers, "Aunt Ira");
            var brother = new FakeLord(clan.ClanMembers, "Brother Mar");
            clan.ClanMembers.Family.Add(aunt);
            clan.ClanMembers.Family.Add(brother);
            clan.ClanMembers.CurrentSelectedMember = aunt;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            new ListNavigator(source).Activate(IndexOf(source, "Brother Mar"));

            Assert.Same(brother, brother.SelectedAtTalk);
        }

        /// <summary>Round 162, the owner's choice: Enter presses the row, as Space does, where it closed the screen before.</summary>
        [Fact]
        public void EnterOnAMember_TalksToThem_AsSpaceDoes()
        {
            var clan = new FakeClan();
            var aunt = new FakeLord(clan.ClanMembers, "Aunt Ira");
            clan.ClanMembers.Family.Add(aunt);
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var play = new ScreenInPlay(registry.Find(Clan + "ClanManagementVM")!, clan, Log);
            int row = IndexOf(KnownScreens.CreateClanSource(clan, Log)!, "Aunt Ira");
            for (int below = 0; below <= row; below++)
            {
                play.Said(play.Keys.MoveNext);
            }

            play.SaidAtEnter();

            Assert.Equal(1, aunt.TalkCalls);
        }

        /// <summary>
        /// Round 89, from the field log: Space on the player's own party said nothing
        /// ("Clan action 'ExecuteChangeLeader' not offered here." in the log only) — the
        /// game shows no Change Leader button for the main party (ClanPartyItemWithPartyVM:
        /// visible for member and caravan parties only, decompile-verified v1.5.7). A row
        /// without a button says so; a button the game disables speaks the game's reason.
        /// </summary>
        [Fact]
        public void SpaceWhereTheGameShowsNoButton_SaysThereIsNoAction()
        {
            var (clan, main, _, _, _) = PartyClan();
            main.IsChangeLeaderVisible = false;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            int mainRow = IndexOf(source, "Polmarc's Party");
            Assert.Equal("No action here.", source.ActivationRefusalAt!(mainRow));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Parties (2 / 3)")));
            Assert.Null(source.ActivationRefusalAt!(IndexOf(source, "Gudra's Party")));
            Assert.Equal(0, main.ChangeLeaderCalls);
        }

        [Fact]
        public void ADisabledButtonSpeaksTheGameReason()
        {
            var (clan, _, other, _, _) = PartyClan();
            other.IsChangeLeaderEnabled = false;
            other.ChangeLeaderHint.HintText = "You cannot do this during a conversation.";
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal(
                "You cannot do this during a conversation.",
                source.ActivationRefusalAt!(IndexOf(source, "Gudra's Party")));
        }

        [Fact]
        public void ThePlayersOwnFamilyRowHasNoTalkButton()
        {
            var clan = new FakeClan();
            var player = new FakeLord(clan.ClanMembers, "Polmarc") { IsTalkVisible = false };
            clan.ClanMembers.Family.Add(player);
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Polmarc")));
            Assert.Equal(0, player.TalkCalls);
        }

        [Fact]
        public void AFinanceLabelWithATrailingSpaceJoinsCleanly()
        {
            ListSource source = KnownScreens.CreateClanSource(new FakeClan(), Log)!;

            Assert.Equal("Total Expenses: -188", source.TextAt(IndexOf(source, "Total Expenses")));
        }

        [Fact]
        public void CandidateCardsReadNameSkillState_AndTheCardProperties()
        {
            var popup = new FakeCardPopup();
            var gudra = new FakeCard
            {
                Title = "Gudra the Shieldmaiden",
                SpriteType = "Skill",
                SpriteName = "Medicine",
                SpriteLabel = "62",
                IsSelected = true,
            };
            gudra.Properties.Add(new FakeCardProperty { Title = "Effects", Value = "+6% healing rate\n\n+2 prisoner morale" });
            gudra.Properties.Add(new FakeCardProperty { Title = "Perks", Value = "No perks" });
            var nobody = new FakeCard { IsSpecialActionItem = true, SpecialAction = "No Assignee" };
            var none = new FakeCard { Title = "Polmarc", SpriteType = "Skill", SpriteName = "Medicine", SpriteLabel = "4" };
            none.Properties.Add(new FakeCardProperty { Title = "No relevant perks/effects" });
            popup.Items.Add(nobody);
            popup.Items.Add(gudra);
            popup.Items.Add(none);

            ListSource source = KnownScreens.CreateClanCardSource(popup, Log)!;
            var navigator = new ListNavigator(source);

            Assert.Equal(3, source.Count());
            Assert.Equal("No Assignee, 1 of 3", navigator.MoveNext());
            Assert.Equal(
                "Gudra the Shieldmaiden, Medicine 62, selected. Effects: +6% healing rate, +2 prisoner morale. "
                    + "Perks: No perks, 2 of 3",
                navigator.MoveNext());
            Assert.Equal("Polmarc, Medicine 4. No relevant perks/effects, 3 of 3", navigator.MoveNext());
        }

        /// <summary>
        /// Round 92, the user's ask: a greyed-out card said why only at the end of its long
        /// line. The reason now follows the name, and Space on it says the name and the
        /// reason without the card's details again.
        /// </summary>
        [Fact]
        public void ADisabledCardSaysWhyRightAfterItsName_AndSpaceRepeatsOnlyThat()
        {
            var popup = new FakeCardPopup();
            var polmarc = new FakeCard
            {
                Title = "Polmarc", SpriteType = "Skill", SpriteName = "Medicine", SpriteLabel = "4", IsDisabled = true,
            };
            polmarc.DisabledHint.HintText = "This hero is already assigned to the maximum amount of roles allowed.";
            polmarc.Properties.Add(new FakeCardProperty { Title = "No relevant perks/effects" });
            popup.Items.Add(polmarc);
            var navigator = new ListNavigator(KnownScreens.CreateClanCardSource(popup, Log)!);

            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed, "
                    + "Medicine 4. No relevant perks/effects, 1 of 1",
                navigator.MoveNext());
            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed",
                navigator.Activate().Announcement);
            Assert.Equal(0, polmarc.Selections);
        }

        /// <summary>
        /// Round 132: the game's Chinese ends a card's line in its own full stop, which goes as a
        /// period does, so that the place follows with its comma. A member's card to send has
        /// such a line with no title (ClanFiefsVM, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void ACardsLineInChinese_LosesTheGamesOwnFullStop()
        {
            var popup = new FakeCardPopup();
            var caladog = new FakeCard { Title = Caladog };
            caladog.Properties.Add(new FakeCardProperty { Value = RelationChanceWithNotables + FullStop });
            popup.Items.Add(caladog);
            var navigator = new ListNavigator(KnownScreens.CreateClanCardSource(popup, Log)!);

            Assert.Equal(Caladog + ", " + RelationChanceWithNotables + ", 1 of 1", navigator.MoveNext());
        }

        /// <summary>
        /// Round 132: a property's title loses a full stop at its end as its lines do, the game's
        /// own too. No title of the game ends in one (counted in its language files, v1.5.7); one
        /// is put after the game's own title here to hold the rule.
        /// </summary>
        [Fact]
        public void ACardsTitleInChinese_LosesTheGamesOwnFullStop()
        {
            var popup = new FakeCardPopup();
            var caladog = new FakeCard { Title = Caladog };
            caladog.Properties.Add(new FakeCardProperty { Title = NoRelevantPerks + FullStop });
            popup.Items.Add(caladog);
            var navigator = new ListNavigator(KnownScreens.CreateClanCardSource(popup, Log)!);

            Assert.Equal(Caladog + ", " + NoRelevantPerks + ", 1 of 1", navigator.MoveNext());
        }

        [Fact]
        public void ADisabledCardSpeaksItsReason_ASkilllessCardNoSprite_AndSpaceSelects()
        {
            var popup = new FakeCardPopup();
            var busy = new FakeCard { Title = "Aunt Ira", SpriteType = "None", IsDisabled = true };
            busy.DisabledHint.HintText = "This hero is not available right now.";
            var workshop = new FakeCard { Title = "Brewery", SpriteType = "Workshop", SpriteName = "brewery" };
            popup.Items.Add(busy);
            popup.Items.Add(workshop);

            ListSource source = KnownScreens.CreateClanCardSource(popup, Log)!;
            var navigator = new ListNavigator(source);

            Assert.True(source.IsDisabledAt(0));
            Assert.Equal("This hero is not available right now.", source.DisabledReasonAt!(0));
            navigator.MoveNext();
            Assert.Equal("Brewery, 2 of 2", navigator.MoveNext());
            new ListNavigator(source).Activate(1);
            Assert.Equal(1, workshop.Selections);
            Assert.Equal("Brewery, selected, 2 of 2", navigator.ReadCurrent());
        }

        /// <summary>
        /// The whole list, top to bottom: the clan's strip, the money under Finance, then the
        /// four tabs, each part under the game's own header with its count. The list has been
        /// in the field since round 36.
        /// </summary>
        [Fact]
        public void TheListReadsTheStripTheMoneyAndEveryPartOfTheFourTabs()
        {
            ListSource source = KnownScreens.CreateClanSource(Everything(), Log)!;

            Assert.Equal(
                new[]
                {
                    "Leader: Polmarc",
                    "Clan Tier: 2",
                    "Renown: 350 of 600 for the next tier",
                    "Finance",
                    "Denars: 5230",
                    "Total Income: 412",
                    "Total Expenses: -188",
                    "Daily Change: 224",
                    "Expected: 5454",
                    "Members",
                    "Family (2)",
                    "Polmarc",
                    "Ira, Governing at Galend",
                    "Companions (1 / 3)",
                    "Gudra, In your party",
                    "Parties",
                    "Parties (2 / 3)",
                    "Polmarc's Party, 12 / 85, Near Galend",
                    "Gudra's Party, 12 / 85, Near Galend",
                    "Caravans (0)",
                    "Garrisons (1)",
                    "Garrison of Galend, 84 / 84, Galend",
                    "Create New Party",
                    "Fiefs",
                    "Towns (1)",
                    "Galend, Governor: Ira, +310",
                    "Castles (0)",
                    "Other",
                    "Workshops (1 / 1)",
                    "Brewery, Galend, + 85",
                    "Alleys (1)",
                    "Backstreet, Galend, +40",
                    "Supporters (2)",
                    "Influential (2), +0.20 Influence",
                },
                Spoken(source));
        }

        [Fact]
        public void TheRenownRowSaysWhenTheHighestTierIsReached()
        {
            var clan = new FakeClan { IsRenownProgressComplete = true };
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Assert.Equal("Renown: 350, highest tier reached", source.TextAt(IndexOf(source, "Renown")));

            clan.IsRenownProgressComplete = false;
            clan.NextTierRenown = 0;
            source = KnownScreens.CreateClanSource(clan, Log)!;
            Assert.Equal("Renown: 350, highest tier reached", source.TextAt(IndexOf(source, "Renown")));
        }

        /// <summary>
        /// The game's headers carry their counts. Where one is blank, the part's own name
        /// stands in, and an empty part says so (field round 36: hiding empty parts hid
        /// what the parts were).
        /// </summary>
        [Fact]
        public void APartWhoseHeaderTheGameLeavesBlank_ReadsItsName_AndNoneWhenEmpty()
        {
            var clan = new FakeClan();
            clan.ClanParties.CaravansText = string.Empty;
            clan.ClanMembers.FamilyText = string.Empty;
            clan.ClanMembers.Family.Add(new FakeLord(clan.ClanMembers, "Polmarc") { IsTalkVisible = false });
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Caravans, none", source.TextAt(IndexOf(source, "Caravans")));
            Assert.Equal("Family", source.TextAt(IndexOf(source, "Family")));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Caravans")));
        }

        /// <summary>
        /// Browsing an income row selects it, as a sighted click does; Space manages a
        /// workshop or an alley after selecting it, and a supporter group has no button.
        /// </summary>
        [Fact]
        public void BrowsingAnIncomeRowSelectsIt_AndSpaceManagesAWorkshopOrAnAlley()
        {
            FakeClan clan = Everything();
            FakeWorkshop brewery = clan.ClanIncome.Incomes[0];
            FakeSupporterGroup group = clan.ClanIncome.SupporterGroups[0];
            FakeAlley alley = clan.ClanIncome.Alleys[0];
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            source.FocusAt!(IndexOf(source, "Brewery"));
            source.FocusAt!(IndexOf(source, "Influential"));
            source.FocusAt!(IndexOf(source, "Backstreet"));
            Assert.Same(brewery, clan.ClanIncome.CurrentSelectedIncome);
            Assert.Same(group, clan.ClanIncome.CurrentSelectedSupporterGroup);
            Assert.Same(alley, clan.ClanIncome.CurrentSelectedAlley);

            clan.ClanIncome.CurrentSelectedIncome = null;
            clan.ClanIncome.CurrentSelectedAlley = null;
            new ListNavigator(source).Activate(IndexOf(source, "Brewery"));
            new ListNavigator(source).Activate(IndexOf(source, "Backstreet"));
            Assert.Same(brewery, brewery.SelectedAtManage);
            Assert.Same(alley, alley.SelectedAtManage);
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Influential")));
        }

        /// <summary>The workshop's panel is not yet confirmed by ear: P2 of docs/FIELD-TESTS.md.</summary>
        [Fact]
        public void TheWorkshopPanelReadsTheRightPanel()
        {
            ListSource source = KnownScreens.CreateClanSource(Everything(), Log)!;

            Assert.Equal("Brewery. Left goes back.", Open(source, "Brewery"));
            Assert.Equal(
                new[]
                {
                    "Brewery, Galend, + 85",
                    "Manage Workshop",
                    "Status: Running",
                    "Current Capital: 10000",
                    "Daily Wage: 100",
                    "Get Input from the Warehouse: off",
                    "Store Outputs in the Warehouse: 0%",
                    "Warehouse Capacity: 12 / 6000",
                    "Inputs: Grain, warehouse 12",
                    "Outputs: Beer, warehouse 0",
                },
                Spoken(source));
        }

        /// <summary>
        /// The share of output stored moves with Left and Right, around the ends as the game's
        /// selector does; Space on it says so. Space flips the warehouse box, and Manage selects
        /// the workshop before the game's card popup opens for it.
        /// </summary>
        [Fact]
        public void TheWorkshopsShareMovesWithTheArrows_TheBoxFlips_AndManageSelectsTheWorkshopFirst()
        {
            FakeClan clan = Everything();
            FakeWorkshop brewery = clan.ClanIncome.Incomes[0];
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Brewery");
            int share = IndexOf(source, "Store Outputs");

            Assert.Equal("Store Outputs in the Warehouse: 25%", source.AdjustAt!(share, +1));
            Assert.Equal("Store Outputs in the Warehouse: 0%", source.AdjustAt!(share, -1));
            Assert.Equal("Store Outputs in the Warehouse: 100%", source.AdjustAt!(share, -1));
            Assert.Equal(4, brewery.WarehousePercentageSelector.SelectedIndex);
            Assert.Equal(share, source.FocusIndexAfterRebuild!(share));
            Assert.Equal("Left and Right change the share.", source.ActivationRefusalAt!(share));

            Assert.Equal("Get Input from the Warehouse: on", source.ActivateForResultAt!(IndexOf(source, "Get Input")));
            Assert.True(brewery.ReceiveInputFromWarehouse);

            clan.ClanIncome.CurrentSelectedIncome = null;
            new ListNavigator(source).Activate(IndexOf(source, "Manage Workshop"));
            Assert.Same(brewery, brewery.SelectedAtManage);
        }

        /// <summary>The alley's panel is not yet confirmed by ear: P2 of docs/FIELD-TESTS.md.</summary>
        [Fact]
        public void TheAlleyPanelReadsItsStats_AndManageSelectsTheAlleyFirst()
        {
            FakeClan clan = Everything();
            FakeAlley alley = clan.ClanIncome.Alleys[0];
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Backstreet. Left goes back.", Open(source, "Backstreet"));
            Assert.Equal(
                new[]
                {
                    "Backstreet, Galend, +40",
                    "Location: Galend",
                    "Troops: 3",
                    "Income: 40 Denars",
                    "Criminal Rating: 0 (+0.5)",
                    // An icon on the screen, whose hover text reads "Manage Alley": the owner
                    // kept the short word (docs/DECISIONS.md, round 117).
                    "Manage alley",
                },
                Spoken(source));

            clan.ClanIncome.CurrentSelectedAlley = null;
            new ListNavigator(source).Activate(IndexOf(source, "Manage alley"));
            Assert.Same(alley, alley.SelectedAtManage);
        }

        /// <summary>The supporters' panel is not yet confirmed by ear: P2 of docs/FIELD-TESTS.md.</summary>
        [Fact]
        public void TheSupportersPanelReadsTheBonusAndTheNames()
        {
            ListSource source = KnownScreens.CreateClanSource(Everything(), Log)!;

            Assert.Equal("Influential (2). Left goes back.", Open(source, "Influential"));
            Assert.Equal(
                new[]
                {
                    "Influential Supporters (2)",
                    "Each Influential supporter provides 0.10 Influence per day.",
                    "Bertold",
                    "Gisela",
                },
                Spoken(source));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Bertold")));
        }

        /// <summary>
        /// A garrison's panel: no roles, no command switches and no Change leader, as the game
        /// hides them; the wage, its limit and the auto recruitment box. The wage limit moves
        /// by 50 between the slider's ends, and Space lifts it or sets it again.
        /// </summary>
        [Fact]
        public void AGarrisonsPanel_AndItsWageLimitByFiftyBetweenItsEnds_AndSpaceLiftsIt()
        {
            var (clan, _, wage) = Garrison();
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;
            Open(source, "Garrison of Galend");
            Assert.Equal(
                new[]
                {
                    "Garrison of Galend, 84 / 84",
                    "Infantry 50, Ranged 30, Cavalry 4, Horse archers 0",
                    "Auto Recruitment: off",
                    "Party Wage: 120/600",
                    "Current Limit: 600",
                },
                Spoken(source));
            int limit = IndexOf(source, "Current Limit");

            Assert.Equal("Current Limit: 650", source.AdjustAt!(limit, +1));
            Assert.Equal(650, wage.CurrentWageLimit);
            Assert.Equal("Party Wage: 120/650", source.TextAt(IndexOf(source, "Party Wage")));
            Assert.Equal("Current Limit: 600", source.AdjustAt!(limit, -1));
            Assert.Equal(limit, source.FocusIndexAfterRebuild!(limit));

            wage.CurrentWageLimit = 1980;
            Assert.Equal("Current Limit: 2000", source.AdjustAt!(limit, +1));
            Assert.Equal("Current Limit: 2000", source.AdjustAt!(limit, +1));
            wage.CurrentWageLimit = 120;
            Assert.Equal("Current Limit: 100", source.AdjustAt!(limit, -1));
            Assert.Equal("Current Limit: 100", source.AdjustAt!(limit, -1));
            Assert.Equal(100, wage.CurrentWageLimit);

            Assert.Equal("Current Limit: Unlimited", source.ActivateForResultAt!(limit));
            Assert.True(wage.IsUnlimitedWage);
            Assert.Equal("Party Wage: 120/Unlimited", source.TextAt(IndexOf(source, "Party Wage")));
            Assert.Equal("Current Limit: Unlimited. Space sets a limit.", source.AdjustAt!(limit, +1));
            Assert.Equal("Current Limit: Unlimited. Space sets a limit.", source.AdjustAt!(limit, -1));

            Assert.Equal("Current Limit: 2000", source.ActivateForResultAt!(limit));
            Assert.False(wage.IsUnlimitedWage);
        }

        /// <summary>
        /// A party in an army says so, in the list and in its panel. A disbanding party says so,
        /// shows no members or roles, and its switches are locked with the game's reason. With
        /// the War Sails expansion, the naval fleet switch follows the others.
        /// </summary>
        [Fact]
        public void APartyInAnArmyOrDisbandingSaysSo_AndTheFleetSwitchComesWithWarSails()
        {
            var (clan, main, other, _, _) = PartyClan();
            main.IsInArmy = true;
            main.InArmyText = "In Army";
            main.AreNavalControlsVisible = true;
            other.HeroMembers.Add(new FakePartyMember { Name = "Gudra" });
            other.Roles.Add(new FakeRole(other, "Quartermaster") { EffectiveOwner = new FakePartyMember { Name = "Gudra" } });
            other.IsDisbanding = true;
            other.DisbandingText = "Disbanding";
            other.IsMembersAndRolesVisible = false;
            other.CanUseActions = false;
            other.ActionsDisabledHint.HintText = "You cannot perform this action while the party is disbanding";
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Polmarc's Party, 12 / 85, Near Galend, In Army", source.TextAt(IndexOf(source, "Polmarc's Party")));
            Open(source, "Polmarc's Party");
            Assert.Equal("Polmarc's Party, 12 / 85, In Army", source.TextAt(0));
            Assert.Equal("Allow naval fleet: off", source.TextAt(IndexOf(source, "Allow donating") + 1));
            Assert.Equal("Allow naval fleet: on", source.ActivateForResultAt!(IndexOf(source, "Allow naval fleet")));
            Assert.True(main.HasFleet);

            source.AdjustAt!(0, -1);
            source.FocusIndexAfterRebuild!(0);
            Open(source, "Gudra's Party");
            Assert.Equal("Gudra's Party, 12 / 85, Disbanding", source.TextAt(0));
            Assert.Equal(-1, TryIndexOf(source, "Members"));
            Assert.Equal(-1, TryIndexOf(source, "Roles"));
            int raiding = IndexOf(source, "Allow raiding villages");
            Assert.True(source.IsDisabledAt(raiding));
            Assert.Equal("You cannot perform this action while the party is disbanding", source.DisabledReasonAt!(raiding));
        }

        /// <summary>
        /// A family member's panel: her relation, governorship and pregnancy after her name
        /// (the town's link read as its name), where she is, the buttons the game shows for
        /// her, and no traits said as such. Every button selects her first, and every row
        /// leads Ctrl plus Period to her page.
        /// </summary>
        [Fact]
        public void AFamilyMembersPanelReadsHerMarks_AndEachButtonSelectsHerFirst()
        {
            var clan = new FakeClan();
            FakeLord ira = AddSister(clan);
            ira.IsPregnant = true;
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Open(source, "Ira");
            Assert.Equal(
                new[]
                {
                    "Ira, Sister of Polmarc, Governor of Galend, Pregnant",
                    "Governing at Galend",
                    "Show on map",
                    "Change name",
                    "Traits, none",
                    "Skills",
                    "Steward 120",
                },
                Spoken(source));
            Assert.All(Enumerable.Range(0, source.Count()), row => Assert.Same(ira, source.ItemAt!(row)));

            clan.ClanMembers.CurrentSelectedMember = null;
            new ListNavigator(source).Activate(IndexOf(source, "Show on map"));
            clan.ClanMembers.CurrentSelectedMember = null;
            new ListNavigator(source).Activate(IndexOf(source, "Change name"));
            Assert.Equal(new[] { "show on map, Ira", "rename, Ira" }, ira.Pressed);
        }

        /// <summary>The fief's panel is not yet confirmed by ear: P2 of docs/FIELD-TESTS.md.</summary>
        [Fact]
        public void AFiefsPanelReadsItsProfitsPlacesAndPeople_AndSendMembersSelectsItFirst()
        {
            var clan = new FakeClan();
            FakeFief galend = AddGalend(clan);
            var hall = new FakeFief(clan.ClanFiefs, "Ocs Hall");
            clan.ClanFiefs.Castles.Add(hall);
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Open(source, "Galend");
            Assert.Equal(
                new[]
                {
                    "Galend",
                    "Prosperity: 3500 (+2)",
                    "Loyalty: 54 (-1)",
                    "Profit",
                    "Taxes: +250",
                    "Tariffs: +100",
                    "Garrison Wages: -40",
                    "Profit: +310",
                    "From Notables: Bertold, Gisela",
                    "Members: Ira",
                    "Send members",
                    "Villages: Furbec",
                    "Governor: Ira",
                    "Assign Governor",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Profit")));

            clan.ClanFiefs.CurrentSelectedFief = hall;
            new ListNavigator(source).Activate(IndexOf(source, "Send members"));
            Assert.Same(galend, galend.SelectedAtSend);
        }

        /// <summary>
        /// The fief list shows a governor's portrait only where the fief has one, under the
        /// column the game heads "Governor" (ClanSettlementTuple and ClanFiefs prefabs, game
        /// version 1.5.7).
        /// </summary>
        [Fact]
        public void AFiefsRowReadsItsGovernorWhereTheScreenShowsOne()
        {
            var clan = new FakeClan();
            FakeFief galend = AddGalend(clan);
            clan.ClanFiefs.Castles.Add(new FakeFief(clan.ClanFiefs, "Ocs Hall") { TotalProfit = new FakeProfit("Profit", "+60") });
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Assert.Equal("Galend, Governor: Ira, +310", source.TextAt(IndexOf(source, "Galend")));
            Assert.Equal("Ocs Hall, +60", source.TextAt(IndexOf(source, "Ocs Hall")));

            galend.HasGovernor = false;
            Assert.Equal("Galend, +310", source.TextAt(IndexOf(source, "Galend")));
        }

        /// <summary>
        /// The game draws three values in its warning colour: a town's loyalty below the line
        /// where rebellion starts, a halted workshop, and a workshop's capital below its low
        /// limit (read from the game's code, v1.5.7). The screen has no word for a colour;
        /// the row says "warning" after the value.
        /// </summary>
        [Fact]
        public void AValueTheScreenDrawsInItsWarningColourSaysSo()
        {
            FakeClan clan = Everything();
            FakeFief galend = clan.ClanFiefs.Settlements[0];
            galend.ItemProperties[1].Value = "22";
            galend.ItemProperties[1].IsWarning = true;
            FakeWorkshop brewery = clan.ClanIncome.Incomes[0];
            brewery.ItemProperties.Clear();
            brewery.ItemProperties.Add(new FakeStat("Status", "Halted", isWarning: true));
            brewery.ItemProperties.Add(new FakeStat("Current Capital", "1500", isWarning: true));
            brewery.ItemProperties.Add(new FakeStat("Daily Wage", "100"));
            ListSource source = KnownScreens.CreateClanSource(clan, Log)!;

            Open(source, "Galend");
            Assert.Equal("Prosperity: 3500 (+2)", source.TextAt(IndexOf(source, "Prosperity")));
            Assert.Equal("Loyalty: 22 (-1), warning", source.TextAt(IndexOf(source, "Loyalty")));

            source.AdjustAt!(0, -1);
            source.FocusIndexAfterRebuild!(0);
            Open(source, "Brewery");
            Assert.Equal("Status: Halted, warning", source.TextAt(IndexOf(source, "Status")));
            Assert.Equal("Current Capital: 1500, warning", source.TextAt(IndexOf(source, "Current Capital")));
            Assert.Equal("Daily Wage: 100", source.TextAt(IndexOf(source, "Daily Wage")));
        }

        /// <summary>
        /// The registration: the screen's name and hint, Enter taken from the game for the row
        /// (round 162), Ctrl plus Period on a member's hero page, and the card popup the actions
        /// open, with its own name, hint and closing words, and the game's Enter as its Done.
        /// </summary>
        [Fact]
        public void TheScreenAndItsCardPopupNameThemselvesAndTheirKeys()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor screen = registry.Find(Clan + "ClanManagementVM")!;
            FakeClan clan = Everything();

            Assert.Equal("Clan", screen.ScreenName);
            Assert.Equal(new[] { "Name" }, screen.AnnounceProperties);
            Assert.Equal(
                "Up and down browse the clan's members, parties, fiefs, and income. "
                    + "Right opens the focused entry's details and buttons, Left comes back. "
                    + "Space acts on the focused entry where an action exists: talk to a member, "
                    + "change a party's leader, send members to a fief, manage a workshop. "
                    + "Escape closes.",
                screen.AttachHint);
            Assert.True(screen.AdjustRebuildsList);
            Assert.True(screen.SuppressEnterActivation);
            Assert.True(screen.TakesScreenKeys);
            Assert.Equal("_hero.EncyclopediaLink", screen.ItemEncyclopediaLinkProperty);
            Assert.Equal("CardSelectionPopup", screen.ActivationPopupProperty);
            Assert.Equal(
                Spoken(KnownScreens.CreateClanSource(clan, Log)!),
                Spoken(screen.CustomListSource!(clan, Log)!));

            ScreenDescriptor popup = screen.ActivationPopupDescriptor!;
            Assert.Equal("Selection", popup.ScreenName);
            Assert.Equal(new[] { "Title" }, popup.AnnounceProperties);
            Assert.Equal("Up and down browse choices, Space selects, Enter confirms, Escape cancels.", popup.AttachHint);
            Assert.Equal(new[] { "ActionResult" }, popup.ActivateAnnounceScreenProperties);
            Assert.True(popup.AnnounceCurrentAfterActivate);
            Assert.True(popup.SuppressEnterActivation);
            Assert.False(popup.TakesScreenKeys);
            Assert.Equal("Done.", popup.PopupConfirmedAnnouncement);
            Assert.Equal("Canceled.", popup.PopupCanceledAnnouncement);
        }

        /// <summary>
        /// Round 147: with no card chosen the game's Enter does nothing, and only the button's
        /// tooltip says why (GauntletClanScreen and ClanCardSelectionPopupVM, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void WithNoCardChosen_EnterSaysTheGamesReason()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var cards = new FakeCardPopup();
            var play = new ScreenInPlay(
                registry.Find(Clan + "ClanManagementVM")!.ActivationPopupDescriptor!, cards, Log);

            Assert.Equal(new[] { "You must choose an item" }, play.SaidAtEnter());

            cards.IsDoneEnabled = true;
            Assert.Empty(play.SaidAtEnter());
        }
    }
}
