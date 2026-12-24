using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The clan screen, with the game's own labels; Expenses keeps the game's trailing space.</summary>
    [StandsFor(ClanTypes.Management + "ClanManagementVM")]
    internal sealed class FakeClan
    {
        public string Name { get; set; } = "dey Polmarc";

        public FakeCardPopup CardSelectionPopup { get; } = new FakeCardPopup();

        public FakeHeroVM Leader { get; } = new FakeHeroVM("Polmarc");

        public string CurrentRenownText { get; set; } = "Clan Tier: 2 ";

        public int CurrentTier { get; set; } = 2;

        public int CurrentRenown { get; set; } = 350;

        public int NextTierRenown { get; set; } = 600;

        public bool IsRenownProgressComplete { get; set; }

        /// <summary>What the mouse shows over the clan's tier, over its renown and over the bar under both.</summary>
        public FakeBasicTooltip RenownHint { get; } = ClanEntries.Tooltip(
            new FakeTooltipRow("Renown", "350"), new FakeTooltipRow("Next Tier:", "600"), new FakeTooltipRow("Next Tier Bonus: ", "Party Size +15"));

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

        /// <summary>
        /// After every order that went through, the game makes the entries of all four tabs anew and
        /// chooses the first of each (ClanManagementVM.RefreshCategoryValues, read from the game's
        /// code, v1.5.7). The people, the places and the parties behind them stay what they are.
        /// </summary>
        public void RefreshCategoryValues()
        {
            ClanFiefs.RefreshAllLists();
            ClanMembers.RefreshMembersList();
            ClanParties.RefreshPartiesList();
            ClanIncome.RefreshList();
        }
    }

    /// <summary>The Members tab: the family, the companions, and the one whose panel is on the right.</summary>
    [StandsFor(ClanTypes.Management + "Categories.ClanMembersVM")]
    internal sealed class FakeMembersTab
    {
        public List<FakeLord> Family { get; } = new List<FakeLord>();

        public List<FakeLord> Companions { get; } = new List<FakeLord>();

        public string FamilyText { get; set; } = "Family (2)";

        public string CompanionsText { get; set; } = "Companions (1 / 3)";

        public string TraitsText { get; set; } = "Traits";

        public string SkillsText { get; set; } = "Skills";

        public FakeLord? CurrentSelectedMember { get; set; }

        public void RefreshMembersList()
        {
            ClanEntries.MakeAnew(Family, member => member.MadeAnew());
            ClanEntries.MakeAnew(Companions, member => member.MadeAnew());
            CurrentSelectedMember = Family.Concat(Companions).FirstOrDefault();
        }
    }

    /// <summary>A member of the clan, as the list on the left shows one and the panel on the right.</summary>
    [StandsFor(ClanTypes.Management + "ClanLordItemVM")]
    internal sealed class FakeLord
    {
        [OnlyInTheFake]
        private readonly FakeMembersTab _tab;

        private readonly FakeHeroOfAClan _hero;

        public FakeLord(FakeMembersTab tab, string name)
        {
            _tab = tab;
            _hero = new FakeHeroOfAClan(name, clan: string.Empty);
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

        public FakeHint RecallHint { get; } = new FakeHint { HintText = "Recall this member to your party." };

        public bool CanShowLocationOfHero { get; set; }

        public FakeHint ShowOnMapHint { get; } = new FakeHint { HintText = "Show hero's location on map." };

        /// <summary>A child has a picture of its own in the list, over which the mouse shows nothing.</summary>
        public bool IsChild { get; set; }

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

        public FakeHeroOfAClan GetHero() => _hero;

        [OnlyInTheFake]
        public FakeLord MadeAnew() => (FakeLord)MemberwiseClone();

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

    /// <summary>The Parties tab: its three lists, the party whose panel is on the right, and the button for a new one.</summary>
    [StandsFor(ClanTypes.Management + "Categories.ClanPartiesVM")]
    internal sealed class FakePartiesTab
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

        public void RefreshPartiesList()
        {
            ClanEntries.MakeAnew(Parties, party => party.MadeAnew());
            ClanEntries.MakeAnew(Caravans, party => party.MadeAnew());
            ClanEntries.MakeAnew(Garrisons, party => party.MadeAnew());
            CurrentSelectedParty = Parties.FirstOrDefault();
        }
    }

    /// <summary>A party, a caravan or a garrison, with the controls that the game shows for it.</summary>
    [StandsFor(ClanTypes.Management + "ClanPartyItemVM")]
    internal sealed class FakeParty
    {
        public FakeParty(FakePartiesTab tab, string name)
        {
            Tab = tab;
            Name = name;
        }

        [OnlyInTheFake]
        public FakePartiesTab Tab { get; }

        /// <summary>The party itself. A hero whose party is still to be made stands in the list without one.</summary>
        public FakePartyBase? Party { get; set; } = new FakePartyBase(null);

        public FakeHeroOfAClan? Leader { get; set; }

        public string Name { get; }

        public string PartySizeText { get; set; } = "12 / 85";

        public string PartyLocationText { get; set; } = "Near Galend";

        public bool IsInArmy { get; set; }

        public string InArmyText { get; set; } = string.Empty;

        public FakeHint InArmyHint { get; } = new FakeHint();

        public bool IsDisbanding { get; set; }

        public string DisbandingText { get; set; } = string.Empty;

        public int InfantryCount { get; set; } = 8;

        public int RangedCount { get; set; } = 3;

        public int CavalryCount { get; set; } = 1;

        public int HorseArcherCount { get; set; }

        /// <summary>Over each of the four numbers the troops of that kind by name. A party that is still to be made has none of these.</summary>
        public FakeBasicTooltip? InfantryHint { get; set; } = ClanEntries.Tooltip(
            FakeTooltipRow.Title("Infantry"), new FakeTooltipRow("Imperial Recruit", "5"), new FakeTooltipRow("Imperial Infantryman", "3"));

        public FakeBasicTooltip? RangedHint { get; set; } = ClanEntries.Tooltip(
            FakeTooltipRow.Title("Archers"), new FakeTooltipRow("Imperial Archer", "3"));

        public FakeBasicTooltip? CavalryHint { get; set; } = ClanEntries.Tooltip(
            FakeTooltipRow.Title("Cavalry"), new FakeTooltipRow("Imperial Equite", "1"));

        public FakeBasicTooltip? HorseArcherHint { get; set; } = ClanEntries.Tooltip(FakeTooltipRow.Title("Horse Archers"));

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

        public FakeHint? AutoRecruitmentHint { get; set; } = new FakeHint
        {
            HintText = "If auto recruitment is enabled, the garrison will recruit troops from notables in the town center and nearby villages.",
        };

        public bool IsChangeLeaderVisible { get; set; } = true;

        public bool IsChangeLeaderEnabled { get; set; } = true;

        public FakeHint ChangeLeaderHint { get; } = new FakeHint { HintText = "Change Party Leader" };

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

        [OnlyInTheFake]
        public FakeParty MadeAnew() => (FakeParty)MemberwiseClone();

        public void OnPartySelection() => Tab.CurrentSelectedParty = this;

        public void ExecuteChangeLeader()
        {
            ChangeLeaderCalls++;
            SelectedAtChangeLeader = Tab.CurrentSelectedParty;
        }
    }

    /// <summary>A hero of a party.</summary>
    [StandsFor(ClanTypes.Management + "ClanPartyMemberItemVM")]
    internal sealed class FakePartyMember
    {
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A role in a party, with who holds it.</summary>
    [StandsFor(ClanTypes.Management + "ClanRoleItemVM")]
    internal sealed class FakeRole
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

        /// <summary>Over the crown that the screen shows on a role no one holds.</summary>
        public FakeHint NotAssignedHint { get; } = new FakeHint { HintText = "Party leader is default for unassigned roles" };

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

    /// <summary>
    /// A party's wage and its limit. The setters do what the game's do: a new limit
    /// rewrites the two texts, and the Unlimited box sets the limit to 2,000 either way.
    /// </summary>
    [StandsFor(ClanTypes.Management + "ClanFinanceExpenseItemVM")]
    internal sealed class FakeExpense
    {
        private int _currentWageLimit = 600;
        private bool _isUnlimitedWage;

        public int CurrentWage { get; set; } = 120;

        public int MinWage { get; } = 100;

        public int MaxWage { get; } = 2000;

        public bool IsEnabled { get; set; } = true;

        public string TitleText { get; } = "Party Wage";

        /// <summary>What the wage is made of.</summary>
        public FakeBasicTooltip CurrentWageTooltip { get; } = ClanEntries.Tooltip(
            FakeTooltipRow.Title("Party Wage"), new FakeTooltipRow("Troops", "150"), new FakeTooltipRow("Drill Master", "-30"));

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

    /// <summary>The Fiefs tab: the towns, the castles, and the governor's button of the one whose panel is on the right.</summary>
    [StandsFor(ClanTypes.Management + "Categories.ClanFiefsVM")]
    internal sealed class FakeFiefsTab
    {
        private FakeFief? _currentSelectedFief;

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

        /// <summary>The button beside the governor is about this one alone: the game words it as it chooses.</summary>
        public FakeFief? CurrentSelectedFief
        {
            get => _currentSelectedFief;
            set
            {
                _currentSelectedFief = value;
                GovernorActionText = value?.HasGovernor == true ? "Change Governor" : "Assign Governor";
            }
        }

        [OnlyInTheFake]
        public FakeFief? SelectedAtAssign { get; private set; }

        public void RefreshAllLists()
        {
            ClanEntries.MakeAnew(Settlements, fief => fief.MadeAnew());
            ClanEntries.MakeAnew(Castles, fief => fief.MadeAnew());
            CurrentSelectedFief = Settlements.Concat(Castles).FirstOrDefault();
        }

        public void ExecuteAssignGovernor() => SelectedAtAssign = CurrentSelectedFief;
    }

    /// <summary>A town or a castle, and a village of one: the game has one type for all three.</summary>
    [StandsFor(ClanTypes.Management + "ClanSettlementItemVM")]
    internal sealed class FakeFief
    {
        [OnlyInTheFake]
        private readonly FakeFiefsTab _tab;

        public FakeFief(FakeFiefsTab tab, string name)
        {
            _tab = tab;
            Name = name;
            Settlement = new FakePlace(name);
        }

        public FakePlace Settlement { get; }

        public string Name { get; }

        public bool HasGovernor => Governor != null;

        /// <summary>None where nobody governs the place (ClanSettlementItemVM.UpdateProperties, read from the game's code, v1.5.7).</summary>
        public FakeHeroVM? Governor { get; set; }

        public List<FakeFiefStat> ItemProperties { get; } = new List<FakeFiefStat>();

        public List<FakeProfit> ProfitItemProperties { get; } = new List<FakeProfit>();

        public FakeProfit TotalProfit { get; set; } = new FakeProfit("Profit", "+0");

        public string VillagesText { get; set; } = "Villages";

        public List<FakeFief> VillagesOwned { get; private set; } = new List<FakeFief>();

        public string NotablesText { get; set; } = "From Notables";

        public List<FakeHeroVM> Notables { get; private set; } = new List<FakeHeroVM>();

        public string MembersText { get; set; } = "Members";

        public List<FakeHeroVM> Members { get; private set; } = new List<FakeHeroVM>();

        public bool IsSendMembersEnabled { get; set; } = true;

        public FakeHint SendMembersHint { get; } = new FakeHint { HintText = "Assign your clan members to Galend" };

        [OnlyInTheFake]
        public FakeFief? SelectedAtSend { get; private set; }

        /// <summary>The same place in an entry of its own, with new pictures of the same people and villages.</summary>
        [OnlyInTheFake]
        public FakeFief MadeAnew()
        {
            var anew = (FakeFief)MemberwiseClone();
            anew.Notables = Notables.ConvertAll(person => new FakeHeroVM(person));
            anew.Members = Members.ConvertAll(person => new FakeHeroVM(person));
            anew.VillagesOwned = VillagesOwned.ConvertAll(village => village.MadeAnew());
            return anew;
        }

        public void OnSettlementSelection() => _tab.CurrentSelectedFief = this;

        public void ExecuteSendMembers() => SelectedAtSend = _tab.CurrentSelectedFief;
    }

    /// <summary>A fief's profit line: its value as the game writes it, with its sign ("+0;-#").</summary>
    [StandsFor(ClanTypes.Collection + "ProfitItemPropertyVM")]
    internal sealed class FakeProfit
    {
        public FakeProfit(string name, string valueString)
        {
            Name = name;
            ValueString = valueString;
        }

        public string Name { get; }

        public string ValueString { get; }

        /// <summary>The screen shows a tooltip here too, where there is one. The game gives none to a fief's profits (v1.5.7).</summary>
        public FakeBasicTooltip? Hint { get; set; }
    }

    /// <summary>The Income tab: workshops, supporters and alleys, each with the one whose panel is on the right.</summary>
    [StandsFor(ClanTypes.Management + "Categories.ClanIncomeVM")]
    internal sealed class FakeIncomeTab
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

        public void RefreshList()
        {
            ClanEntries.MakeAnew(Incomes, workshop => workshop.MadeAnew());
            ClanEntries.MakeAnew(SupporterGroups, group => group.MadeAnew());
            ClanEntries.MakeAnew(Alleys, alley => alley.MadeAnew());
            CurrentSelectedIncome = Incomes.FirstOrDefault();
        }
    }

    /// <summary>A workshop, with what it makes and what it has to do with the warehouse.</summary>
    [StandsFor(ClanTypes.Management + "ClanFinance.ClanFinanceWorkshopItemVM")]
    internal sealed class FakeWorkshop
    {
        [OnlyInTheFake]
        private readonly FakeIncomeTab _tab;

        public FakeWorkshop(FakeIncomeTab tab, string name, string location, string incomeValueText)
        {
            _tab = tab;
            Name = name;
            Location = location;
            IncomeValueText = incomeValueText;
            Workshop = new FakeWorkshopOfATown(name);
        }

        public FakeWorkshopOfATown Workshop { get; }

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

        /// <summary>Over the number behind the inputs: what comes and goes a day.</summary>
        public FakeBasicTooltip InputWarehouseCountsTooltip { get; } = ClanEntries.Tooltip(
            FakeTooltipRow.Title("Daily Change"), new FakeTooltipRow("Grain", "-2.0"));

        /// <summary>Nothing of the output goes into the warehouse, so the game has no rows for it.</summary>
        public FakeBasicTooltip OutputWarehouseCountsTooltip { get; } = ClanEntries.Tooltip();

        public string UseWarehouseAsInputText { get; } = "Get Input from the Warehouse";

        public FakeHint UseWarehouseAsInputHint { get; } = new FakeHint
        {
            HintText = "If there are no raw materials in the warehouse, the workshop will buy raw materials from the market until the warehouse is restocked",
        };

        public bool ReceiveInputFromWarehouse { get; set; }

        public string StoreOutputPercentageText { get; } = "Store Outputs in the Warehouse";

        public FakeHint StoreOutputPercentageHint { get; } = new FakeHint
        {
            HintText = "When the warehouse is full, the workshop will sell the products to the town market",
        };

        public FakeSelector WarehousePercentageSelector { get; } = new FakeSelector(0, "0%", "25%", "50%", "75%", "100%");

        public string WarehouseCapacityText { get; } = "Warehouse Capacity";

        public string WarehouseCapacityValue { get; set; } = string.Empty;

        public FakeHint ManageWorkshopHint { get; } = new FakeHint { HintText = "Manage Workshop" };

        [OnlyInTheFake]
        public FakeWorkshop? SelectedAtManage { get; private set; }

        [OnlyInTheFake]
        public FakeWorkshop MadeAnew() => (FakeWorkshop)MemberwiseClone();

        public void OnIncomeSelection() => _tab.CurrentSelectedIncome = this;

        public void ExecuteToggleWarehouseUsage() => ReceiveInputFromWarehouse = !ReceiveInputFromWarehouse;

        public void ExecuteManageWorkshop() => SelectedAtManage = _tab.CurrentSelectedIncome;
    }

    /// <summary>The workshop itself, which the entry on the screen is about.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Settlements.Workshops.Workshop")]
    internal sealed class FakeWorkshopOfATown
    {
        [OnlyInTheFake]
        private readonly string _name;

        public FakeWorkshopOfATown(string name)
        {
            _name = "The workshop " + name;
        }

        public override string ToString() => _name;
    }

    /// <summary>The alley itself.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Settlements.Alley")]
    internal sealed class FakeAlleyOfATown
    {
    }

    /// <summary>A workshop's or an alley's stat.</summary>
    [StandsFor(ClanTypes.Collection + "SelectableItemPropertyVM")]
    internal sealed class FakeStat
    {
        public FakeStat(string name, string value, bool isWarning = false, string? hint = null)
        {
            Name = name;
            Value = value;
            IsWarning = isWarning;
            Hint = hint == null ? null : new FakeBasicTooltip(() => hint);
        }

        /// <summary>None for a workshop that runs, for its wage, and for an alley's stats.</summary>
        public FakeBasicTooltip? Hint { get; }

        public string Name { get; }

        public string Value { get; }

        /// <summary>The game's: a halted workshop, or its capital below the low limit.</summary>
        public bool IsWarning { get; }
    }

    /// <summary>An alley.</summary>
    [StandsFor(ClanTypes.Management + "ClanFinance.ClanFinanceAlleyItemVM")]
    internal sealed class FakeAlley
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

        public FakeAlleyOfATown Alley { get; } = new FakeAlleyOfATown();

#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        /// <summary>The one of the clan who leads it, and in the list's picture the only thing that says who.</summary>
        private readonly FakeHeroOfAClan _alleyOwner = new FakeHeroOfAClan("Gudra", clan: string.Empty);
#pragma warning restore IDE0052

        public FakeHint ManageAlleyHint { get; } = new FakeHint { HintText = "Manage Alley" };

        public string Name { get; }

        public string Location { get; }

        public string IncomeText { get; }

        public List<FakeStat> ItemProperties { get; } = new List<FakeStat>();

        [OnlyInTheFake]
        public FakeAlley? SelectedAtManage { get; private set; }

        [OnlyInTheFake]
        public FakeAlley MadeAnew() => (FakeAlley)MemberwiseClone();

        public void OnIncomeSelection() => _tab.CurrentSelectedAlley = this;

        public void ExecuteManageAlley() => SelectedAtManage = _tab.CurrentSelectedAlley;
    }

    /// <summary>
    /// The notables of one power rank who support the clan. The texts are made as the
    /// game's Refresh makes them, influence icon and all; speech drops the icon.
    /// </summary>
    [StandsFor(ClanTypes.Management + "Supporters.ClanSupporterGroupVM")]
    internal sealed class FakeSupporterGroup
    {
        [OnlyInTheFake]
        private readonly FakeIncomeTab _tab;

#pragma warning disable IDE0052 // read by its name through reflection, as the game's own is
        private readonly float _influenceBonus;
#pragma warning restore IDE0052

        /// <param name="bonus">What each of them brings a day. The game makes one group for each such number.</param>
        public FakeSupporterGroup(FakeIncomeTab tab, string rank, string bonus, string total, params string[] names)
        {
            _tab = tab;
            _influenceBonus = float.Parse(bonus, CultureInfo.InvariantCulture);
            Supporters = names.Select(name => new FakeSupporter(name)).ToList();
            Name = $"{rank} ({names.Length})";
            TitleText = $"{rank} Supporters ({names.Length})";
            TotalInfluence = $"+{total}{ClanEntries.InfluenceIcon}";
            InfluenceBonusDescription = $"Each {rank} supporter provides {bonus}{ClanEntries.InfluenceIcon} per day.";
        }

        public string Name { get; }

        public string TitleText { get; }

        public string TotalInfluence { get; }

        public string InfluenceBonusDescription { get; }

        public List<FakeSupporter> Supporters { get; }

        [OnlyInTheFake]
        public FakeSupporterGroup MadeAnew() => (FakeSupporterGroup)MemberwiseClone();

        public void ExecuteSelect() => _tab.CurrentSelectedSupporterGroup = this;
    }

    /// <summary>A notable who supports the clan.</summary>
    [StandsFor(ClanTypes.Management + "Supporters.ClanSupporterItemVM")]
    internal sealed class FakeSupporter
    {
        public FakeSupporter(string name)
        {
            Hero = new FakeHeroVM(name);
        }

        public FakeHeroVM Hero { get; }
    }

    /// <summary>The choice of cards that the clan's actions open.</summary>
    [StandsFor(ClanTypes.Management + "ClanCardSelectionPopupVM")]
    internal sealed class FakeCardPopup
    {
        public bool IsVisible { get; set; }

        public string Title { get; set; } = "Assign as Surgeon";

        public List<FakeCard> Items { get; } = new List<FakeCard>();

        public bool IsDoneEnabled { get; set; }

        public string DoneLbl => "Done";

        public FakeHint DisabledHint { get; } = new FakeHint("You must choose an item");
    }

    /// <summary>A card: a person, a workshop, or an action in words.</summary>
    [StandsFor(ClanTypes.Management + "ClanCardSelectionPopupItemVM")]
    internal sealed class FakeCard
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

    /// <summary>A line of a card.</summary>
    [StandsFor(ClanTypes.Management + "ClanCardSelectionPopupItemPropertyVM")]
    internal sealed class FakeCardProperty
    {
        public string Title { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;
    }

    /// <summary>The namespaces of the clan screen's view models.</summary>
    internal static class ClanTypes
    {
        public const string Collection = "TaleWorlds.CampaignSystem.ViewModelCollection.";

        public const string Management = Collection + "ClanManagement.";
    }

    /// <summary>What the tests fill the clan screen with, and the game's own texts and pictures in it.</summary>
    internal static class ClanEntries
    {
        /// <summary>A tooltip with these rows.</summary>
        public static FakeBasicTooltip Tooltip(params object[] rows) => new FakeBasicTooltip(() => rows.ToList());

        /// <summary>The game empties a list of the screen and fills it with new entries for the same things.</summary>
        public static void MakeAnew<T>(List<T> entries, Converter<T, T> copy)
        {
            List<T> anew = entries.ConvertAll(copy);
            entries.Clear();
            entries.AddRange(anew);
        }

        /// <summary>A clan with an entry in every part of the screen.</summary>
        public static FakeClan Everything()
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

        public static (FakeClan Clan, FakeParty Main, FakeParty Other, FakeRole Surgeon, FakeRole Scout) PartyClan()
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

        /// <summary>
        /// The player's sister, who governs Galend: the game links the town's name in her
        /// governorship, and the main hero's own row has no activity and no Talk button.
        /// </summary>
        public static FakeLord AddSister(FakeClan clan)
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

        public static FakeLord Gudra(FakeClan clan)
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
        public static (FakeClan Clan, FakeParty Garrison, FakeExpense Wage) Garrison()
        {
            var clan = new FakeClan();
            var (garrison, wage) = AddGarrison(clan);
            return (clan, garrison, wage);
        }

        public static (FakeParty Garrison, FakeExpense Wage) AddGarrison(FakeClan clan)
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
        /// What the game does to a party's controls while the map's actions are locked, as
        /// while the player is a prisoner: CanUseActions goes off, the wage controls go off
        /// with it, and the reason goes into the hints (read from the game's code, v1.5.7).
        /// </summary>
        public static void LockActions(FakeParty party)
        {
            party.CanUseActions = false;
            party.ActionsDisabledHint.HintText = Imprisoned;
            party.AutoRecruitmentHint = new FakeHint(Imprisoned);
            if (party.ExpenseItem != null)
            {
                party.ExpenseItem.IsEnabled = false;
                party.ExpenseItem.WageLimitHint.HintText = Imprisoned;
            }
        }

        /// <summary>The game's reason while the player is a prisoner (read from the game's strings, v1.5.7).</summary>
        public const string Imprisoned = "You cannot perform this action while you are imprisoned.";

        /// <summary>Galend, governed by Ira, with its profit lines, its village, two notables and Ira there.</summary>
        public static FakeFief AddGalend(FakeClan clan)
        {
            var galend = new FakeFief(clan.ClanFiefs, "Galend")
            {
                Governor = new FakeHeroVM("Ira"),
                TotalProfit = new FakeProfit("Profit", "+310"),
            };
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Prosperity", Value = "3500", ChangeAmount = 2 });
            galend.ItemProperties.Add(new FakeFiefStat { Name = "Loyalty", Value = "54", ChangeAmount = -1 });
            galend.ProfitItemProperties.Add(new FakeProfit("Taxes", "+250"));
            galend.ProfitItemProperties.Add(new FakeProfit("Tariffs", "+100"));
            galend.ProfitItemProperties.Add(new FakeProfit("Garrison Wages", "-40"));
            galend.VillagesOwned.Add(new FakeFief(clan.ClanFiefs, "Furbec"));
            galend.Notables.Add(new FakeHeroVM("Bertold"));
            galend.Notables.Add(new FakeHeroVM("Gisela"));
            galend.Members.Add(new FakeHeroVM("Ira"));
            clan.ClanFiefs.Settlements.Add(galend);
            clan.ClanFiefs.TownsText = "Towns (1)";
            return galend;
        }

        /// <summary>A brewery in Galend, as the game fills its panel: status, capital, wage, goods, warehouse.</summary>
        public static FakeWorkshop AddBrewery(FakeClan clan)
        {
            var brewery = new FakeWorkshop(clan.ClanIncome, "Brewery", "Galend", "+ 85")
            {
                InputProducts = "Grain",
                OutputProducts = "Beer",
                WarehouseCapacityValue = "12 / 6000",
                WarehouseInputAmount = 12,
            };
            brewery.ItemProperties.Add(new FakeStat("Status", "Running"));
            brewery.ItemProperties.Add(new FakeStat("Current Capital", "10000", hint: SharesItsProfits));
            brewery.ItemProperties.Add(new FakeStat("Daily Wage", "100"));
            clan.ClanIncome.Incomes.Add(brewery);
            clan.ClanIncome.WorkshopText = "Workshops (1 / 1)";
            return brewery;
        }

        /// <summary>What the game says over a workshop's capital while it is high enough (read from the game's code, v1.5.7).</summary>
        public const string SharesItsProfits = "This workshop will send 20% of its profits above 10000 capital to your treasury";

        /// <summary>Galend's Backstreet, with the stats the game lists for an alley, coin and crime icons and all.</summary>
        public static FakeAlley AddBackstreet(FakeClan clan)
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

        /// <summary>Two influential notables of Galend who support the clan, 0.10 influence a day each.</summary>
        public static FakeSupporterGroup AddSupporters(FakeClan clan)
        {
            var group = new FakeSupporterGroup(clan.ClanIncome, "Influential", "0.10", "0.20", "Bertold", "Gisela");
            clan.ClanIncome.SupporterGroups.Add(group);
            clan.ClanIncome.SupportersText = "Supporters (2)";
            return group;
        }

        /// <summary>A town's name as the game links it in a text (read from the game's code, v1.5.7).</summary>
        public const string GalendLink = "<a style=\"Link.Settlement\" href=\"event:Settlement-town_V5\"><b>Galend</b></a>";

        /// <summary>The icon the game puts after an amount of gold (read from the game's code, v1.5.7).</summary>
        public const string GoldIcon = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";

        /// <summary>The icon the game puts after an alley's criminal rating (read from the game's code, v1.5.7).</summary>
        public const string CrimeIcon = "<img src=\"SPGeneral\\MapOverlay\\Settlement\\icon_crime\" extend=\"12\">";

        /// <summary>The icon the game puts after an amount of influence (read from the game's code, v1.5.7).</summary>
        public const string InfluenceIcon = "<img src=\"General\\Icons\\Influence@2x\" extend=\"5\">";
    }
}
