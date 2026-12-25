using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The namespaces of the kingdom screen's view models.</summary>
    internal static class KingdomTypes
    {
        public const string Management = "TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.";

        public const string ArmyManagement = "TaleWorlds.CampaignSystem.ViewModelCollection.ArmyManagement.";
    }

    /// <summary>
    /// The kingdom screen as its view model keeps it (read from the game's code, v1.5.7): the
    /// kingdom's name and leader, five tabs of which one is shown, the leave or abdicate button
    /// and the rename button, and the election and gift popups. The tabs go round both ways, as
    /// the game's own tab keys do.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "KingdomManagementVM")]
    internal sealed class FakeKingdomScreen
    {
        private int _currentCategory;

        public FakeKingdomScreen()
        {
            SetSelectedCategory(0);
        }

        public string Name { get; set; } = "Vlandia";

        public string ClansText { get; set; } = "Clans";

        public string FiefsText { get; set; } = "Fiefs";

        public string PoliciesText { get; set; } = "Policies";

        public string ArmiesText { get; set; } = "Armies";

        public string DiplomacyText { get; set; } = "Diplomacy";

        public string LeaderText { get; set; } = "Leader";

        public FakeHeroVM? Leader { get; set; } = new FakeHeroVM("Derthert");

        public string KingdomActionText { get; set; } = "Leave Kingdom";

        public bool IsKingdomActionEnabled { get; set; } = true;

        /// <summary>The leave or abdicate button's hover: the game's reasons it is disabled, one to a line, or nothing.</summary>
        public FakeBasicTooltip KingdomActionHint { get; set; } = new FakeBasicTooltip(() => string.Empty);

        public bool PlayerCanChangeKingdomName { get; set; }

        public FakeHint ChangeKingdomNameHint { get; } = new FakeHint("Only the ruler of the kingdom can change its name.");

        public FakeKingdomClans Clan { get; } = new FakeKingdomClans();

        public FakeKingdomFiefs Settlement { get; } = new FakeKingdomFiefs();

        public FakeKingdomPolicies Policy { get; } = new FakeKingdomPolicies();

        public FakeKingdomArmies Army { get; } = new FakeKingdomArmies();

        public FakeKingdomDiplomacy Diplomacy { get; } = new FakeKingdomDiplomacy();

        public FakeKingdomDecisions Decision { get; } = new FakeKingdomDecisions();

        public FakeGiftFief GiftFief { get; } = new FakeGiftFief();

        /// <summary>The buttons pressed, by their label.</summary>
        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        /// <summary>Who hears the tabs tell of a change, by the name of what changed.</summary>
        [OnlyInTheFake]
        public Action<string>? Reports { get; set; }

        public void SelectNextCategory() => SetSelectedCategory((_currentCategory + 1) % 5);

        public void SelectPreviousCategory() => SetSelectedCategory(_currentCategory == 0 ? 4 : _currentCategory - 1);

        public void ExecuteKingdomAction() => Pressed.Add(KingdomActionText);

        public void ExecuteChangeKingdomName() => Pressed.Add("Change Kingdom Name");

        /// <summary>
        /// As the game's: the tab that was shown is hidden first, then the one chosen is shown,
        /// and each tells of its change by itself. In between no tab is shown.
        /// </summary>
        public void SetSelectedCategory(int index)
        {
            var tabs = new FakeKingdomTab[] { Clan, Settlement, Policy, Army, Diplomacy };
            foreach (FakeKingdomTab tab in tabs)
            {
                Show(tab, false);
            }

            _currentCategory = index;
            Show(tabs[index], true);
        }

        private void Show(FakeKingdomTab tab, bool show)
        {
            if (tab.Show != show)
            {
                tab.Show = show;
                Reports?.Invoke(nameof(FakeKingdomTab.Show));
            }
        }
    }

    /// <summary>
    /// A tab of the kingdom screen: shown or hidden by the screen's category switch. The tab
    /// sets its flag when it selects an entry; while the flag is down, the screen shows the
    /// tab's words, as "No Clan Selected", in place of the entry's panel and buttons
    /// (KingdomCategoryVM and the tabs' prefabs, read from the game's code and the screen's
    /// prefabs, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "KingdomCategoryVM")]
    internal abstract class FakeKingdomTab
    {
        protected FakeKingdomTab(string noItemSelectedText)
        {
            NoItemSelectedText = noItemSelectedText;
        }

        public bool Show { get; set; }

        public string NoItemSelectedText { get; set; }

        public bool IsAcceptableItemSelected { get; set; }
    }

    /// <summary>
    /// An entry of a tab's list. A click on it, OnSelect, makes it the tab's current entry. Each
    /// tab selects its first entry by itself, as the game's do; an empty list leaves none.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "KingdomItemVM")]
    internal abstract class FakeKingdomItem
    {
        public bool IsSelected { get; set; }

        public abstract void OnSelect();
    }

    /// <summary>
    /// The Clans tab: the kingdom's clans, and support and expel for the selected one, each with
    /// its cost, its explanation, and its hint for when the game greys the button out.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Clans.KingdomClanVM")]
    internal sealed class FakeKingdomClans : FakeKingdomTab
    {
        public FakeKingdomClans()
            : base("No Clan Selected")
        {
        }

        public List<FakeKingdomClan> Clans { get; } = new List<FakeKingdomClan>();

        public FakeKingdomClan? CurrentSelectedClan { get; set; }

        /// <summary>The word over the selected clan's members in its panel.</summary>
        public string MembersText { get; set; } = "Members";

        /// <summary>The word over the selected clan's fiefs in its panel.</summary>
        public string FiefsText { get; set; } = "Fiefs";

        public string SupportText { get; set; } = "Support";

        public int SupportCost { get; set; } = 50;

        public string SupportActionExplanationText { get; set; } =
            "Spend your own influence to increase the influence of the selected clan";

        public bool CanSupportCurrentClan { get; set; } = true;

        public FakeHint SupportHint { get; } = new FakeHint();

        public string ExpelActionText { get; set; } = "Propose";

        public int ExpelCost { get; set; } = 200;

        public string ExpelActionExplanationText { get; set; } =
            "Propose to expel this clan from the kingdom (Low support)";

        public bool CanExpelCurrentClan { get; set; } = true;

        public FakeHint ExpelHint { get; } = new FakeHint();

        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        /// <summary>Support has the game make its list anew, and choose the same clan again (KingdomClanVM, read from the game's code, v1.5.7).</summary>
        public void ExecuteSupport()
        {
            Pressed.Add($"Support {CurrentSelectedClan?.Name}");
            int chosen = CurrentSelectedClan == null ? -1 : Clans.IndexOf(CurrentSelectedClan);
            RefreshClan();
            if (chosen >= 0)
            {
                OnClanSelection(Clans[chosen]);
            }
        }

        /// <summary>
        /// The game makes every clan of the list anew, with the pictures of its members and its
        /// fiefs, and chooses the first one. It does so after every vote (KingdomClanVM and
        /// KingdomManagementVM.OnRefresh, read from the game's code, v1.5.7).
        /// </summary>
        public void RefreshClan()
        {
            List<FakeKingdomClan> anew = Clans.ConvertAll(clan => clan.MadeAnew());
            Clans.Clear();
            Clans.AddRange(anew);
            if (Clans.Count > 0)
            {
                OnClanSelection(Clans[0]);
            }
        }

        public void ExecuteExpelCurrentClan() => Pressed.Add($"Expel {CurrentSelectedClan?.Name}");

        /// <summary>A clan of the list. Its type is the game's: 0 a clan, 1 the ruling clan, 2 mercenaries.</summary>
        [OnlyInTheFake]
        public FakeKingdomClan Add(string name, int type, int tier, int members, int fiefs, int influence)
        {
            var clan = FakeKingdomClan.Of(OnClanSelection, name, type, tier, members, fiefs, influence);
            Clans.Add(clan);
            if (CurrentSelectedClan == null)
            {
                OnClanSelection(clan);
            }

            return clan;
        }

        private void OnClanSelection(FakeKingdomClan clan)
        {
            CurrentSelectedClan = FakeKingdomClan.Choose(CurrentSelectedClan, clan);
            IsAcceptableItemSelected = true;
        }
    }

    /// <summary>A clan as the Clans tab and the gift popup list it.</summary>
    [StandsFor(KingdomTypes.Management + "Clans.KingdomClanItemVM")]
    internal sealed class FakeKingdomClan : FakeKingdomItem
    {
        private readonly Action<FakeKingdomClan> _onSelect;

        public FakeKingdomClan(Action<FakeKingdomClan> onSelect, string name)
        {
            _onSelect = onSelect;
            Name = name;
        }

        public string Name { get; set; }

        public int ClanType { get; set; }

        /// <summary>The game's text ends with a space: "Clan Tier: {TIER} ".</summary>
        public string TierText { get; set; } = string.Empty;

        public int NumOfMembers { get; set; }

        public int NumOfFiefs { get; set; }

        public int Influence { get; set; }

        /// <summary>The clan's heroes, each a portrait with a name in the clan's panel.</summary>
        public List<FakeHeroVM> Members { get; } = new List<FakeHeroVM>();

        /// <summary>The clan's towns and castles, each a picture with a name in the clan's panel.</summary>
        public List<FakeKingdomClanFief> Fiefs { get; } = new List<FakeKingdomClanFief>();

        public override void OnSelect() => _onSelect(this);

        [OnlyInTheFake]
        public FakeKingdomClan WithMembers(params string[] names)
        {
            Members.AddRange(names.Select(name => new FakeHeroVM(name)));
            return this;
        }

        [OnlyInTheFake]
        public FakeKingdomClan WithFiefs(params string[] names)
        {
            Fiefs.AddRange(names.Select(name => new FakeKingdomClanFief(name)));
            return this;
        }

        /// <summary>The same clan in an entry of its own, with new pictures of the same people and places.</summary>
        [OnlyInTheFake]
        public FakeKingdomClan MadeAnew()
        {
            var anew = new FakeKingdomClan(_onSelect, Name)
            {
                ClanType = ClanType,
                TierText = TierText,
                NumOfMembers = NumOfMembers,
                NumOfFiefs = NumOfFiefs,
                Influence = Influence,
            };
            anew.Members.AddRange(Members.Select(member => new FakeHeroVM(member)));
            anew.Fiefs.AddRange(Fiefs.Select(fief => new FakeKingdomClanFief(fief)));
            return anew;
        }

        [OnlyInTheFake]
        public static FakeKingdomClan Of(
            Action<FakeKingdomClan> onSelect, string name, int type, int tier, int members, int fiefs, int influence)
        {
            return new FakeKingdomClan(onSelect, name)
            {
                ClanType = type,
                TierText = $"Clan Tier: {tier} ",
                NumOfMembers = members,
                NumOfFiefs = fiefs,
                Influence = influence,
            };
        }

        /// <summary>
        /// The one selection of both fakes that list clans: the clan chosen before is no longer
        /// selected, and the new one is.
        /// </summary>
        [OnlyInTheFake]
        public static FakeKingdomClan Choose(FakeKingdomClan? before, FakeKingdomClan clan)
        {
            if (before != null)
            {
                before.IsSelected = false;
            }

            clan.IsSelected = true;
            return clan;
        }
    }

    /// <summary>A town or castle of a clan, in the clan's panel.</summary>
    [StandsFor(KingdomTypes.Management + "Clans.KingdomClanFiefItemVM")]
    internal sealed class FakeKingdomClanFief
    {
        private readonly FakePlace Settlement;

        public FakeKingdomClanFief(string name)
        {
            FiefName = name;
            Settlement = new FakePlace(name);
        }

        /// <summary>A new picture of the place on another.</summary>
        public FakeKingdomClanFief(FakeKingdomClanFief before)
        {
            FiefName = before.FiefName;
            Settlement = before.Settlement;
        }

        public string FiefName { get; set; }
    }

    /// <summary>
    /// The Fiefs tab: the kingdom's towns and castles, and one action on the selected fief. The
    /// game words the action by the case: "Propose" to annex, "Gift" or "Give Away" for a fief of
    /// your own, "Resolve Decision" while a vote on it waits.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Settlements.KingdomSettlementVM")]
    internal sealed class FakeKingdomFiefs : FakeKingdomTab
    {
        public FakeKingdomFiefs()
            : base("No Settlement Selected")
        {
        }

        public List<FakeKingdomFief> Settlements { get; } = new List<FakeKingdomFief>();

        public FakeKingdomFief? CurrentSelectedSettlement { get; set; }

        /// <summary>The list's column word, beside the owner's portrait in the panel.</summary>
        public string OwnerText { get; set; } = "Owner";

        /// <summary>The word over the selected fief's villages in its panel.</summary>
        public string VillagesText { get; set; } = "Villages";

        public string AnnexText { get; set; } = "Propose";

        public bool HasCost { get; set; } = true;

        public int AnnexCost { get; set; } = 100;

        public string AnnexActionExplanationText { get; set; } =
            "Bring forward the proposal to give this settlement to someone else (Low support)";

        public bool CanAnnexCurrentSettlement { get; set; } = true;

        public FakeHint AnnexHint { get; } = new FakeHint();

        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        public void ExecuteAnnex() => Pressed.Add($"{AnnexText} {CurrentSelectedSettlement?.Name}");

        [OnlyInTheFake]
        public FakeKingdomFief Add(string name, string owner, int prosperity, int defenders, params string[] villages)
        {
            var fief = new FakeKingdomFief(OnSettlementSelection, name)
            {
                Owner = new FakeHeroVM(owner),
                Prosperity = prosperity,
                Defenders = defenders,
            };
            fief.Villages.AddRange(villages.Select(village => new FakeKingdomVillage(village)));
            Settlements.Add(fief);
            if (CurrentSelectedSettlement == null)
            {
                OnSettlementSelection(fief);
            }

            return fief;
        }

        private void OnSettlementSelection(FakeKingdomFief fief)
        {
            if (CurrentSelectedSettlement != null)
            {
                CurrentSelectedSettlement.IsSelected = false;
            }

            CurrentSelectedSettlement = fief;
            fief.IsSelected = true;
            IsAcceptableItemSelected = true;
        }
    }

    /// <summary>
    /// A town or castle of the Fiefs tab. The game fills its prosperity and its defenders: for a
    /// town or a castle, the men of the garrison. It never fills the row's garrison, militia or
    /// governor, and has no number of villages for the row's box, which this fake therefore
    /// leaves out (read from the game's code, v1.5.7). Its panel lists its stats and villages.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Settlements.KingdomSettlementItemVM")]
    internal sealed class FakeKingdomFief : FakeKingdomItem
    {
        private readonly Action<FakeKingdomFief> _onSelect;

        public FakeKingdomFief(Action<FakeKingdomFief> onSelect, string name)
        {
            _onSelect = onSelect;
            Name = name;
            Settlement = new FakePlace(name);
        }

        /// <summary>The fief itself, behind the picture on its row and in its panel.</summary>
        public FakePlace Settlement { get; }

        public string Name { get; set; }

        public FakeHeroVM? Owner { get; set; }

        public int Prosperity { get; set; }

        public int Defenders { get; set; }

        /// <summary>The fief's stats, as the clan screen's fief panel lists them too.</summary>
        public List<FakeFiefStat> ItemProperties { get; } = new List<FakeFiefStat>();

        /// <summary>The villages bound to the fief.</summary>
        public List<FakeKingdomVillage> Villages { get; } = new List<FakeKingdomVillage>();

        public override void OnSelect() => _onSelect(this);
    }

    /// <summary>A village bound to a fief, a picture with its name in the fief's panel. The game keeps the type with the armies'.</summary>
    [StandsFor(KingdomTypes.Management + "Armies.KingdomSettlementVillageItemVM")]
    internal sealed class FakeKingdomVillage
    {
        private readonly FakeVillage _village;

        public FakeKingdomVillage(string name)
        {
            Name = name;
            _village = new FakeVillage(name);
        }

        public string Name { get; set; }
    }

    /// <summary>
    /// The Policies tab. The game keeps two lists, the active policies and the others, and the
    /// screen shows both. When the tab opens, the game selects the first active policy, or none
    /// when the kingdom has none (KingdomPoliciesVM, read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Policies.KingdomPoliciesVM")]
    internal sealed class FakeKingdomPolicies : FakeKingdomTab
    {
        public FakeKingdomPolicies()
            : base("No Policy Selected")
        {
        }

        public List<FakeKingdomPolicy> ActivePolicies { get; } = new List<FakeKingdomPolicy>();

        public List<FakeKingdomPolicy> OtherPolicies { get; } = new List<FakeKingdomPolicy>();

        public FakeKingdomPolicy? CurrentSelectedPolicy { get; set; }

        public string ActivePoliciesText { get; set; } = "Active Policies";

        public string OtherPoliciesText { get; set; } = "Other Policies";

        public string NumOfActivePoliciesText => $"({ActivePolicies.Count})";

        public string NumOfOtherPoliciesText => $"({OtherPolicies.Count})";

        public string ProposeOrDisavowText { get; set; } = "Propose";

        public int ProposalAndDisavowalCost { get; set; } = 100;

        public string PolicyLikelihoodText { get; set; } = "45%";

        public string ProposeActionExplanationText { get; set; } = "Consider enacting this policy";

        public bool CanProposeOrDisavowPolicy { get; set; } = true;

        public FakeHint DoneHint { get; } = new FakeHint();

        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        public void ExecuteProposeOrDisavow() => Pressed.Add($"{ProposeOrDisavowText} {CurrentSelectedPolicy?.Name}");

        [OnlyInTheFake]
        public FakeKingdomPolicy Add(bool active, string name, string explanation, params string[] effects)
        {
            var policy = new FakeKingdomPolicy(OnPolicySelect, name)
            {
                Explanation = explanation,
                PolicyAcceptanceText = active ? "Support for abolishing" : "Support for enacting",
            };
            policy.PolicyEffectList.AddRange(effects.Select(effect => new FakeStringItemWithHint(effect)));
            (active ? ActivePolicies : OtherPolicies).Add(policy);
            if (CurrentSelectedPolicy == null && active)
            {
                OnPolicySelect(policy);
            }

            return policy;
        }

        /// <summary>
        /// As the game's: one button for both lists, which proposes to enact another policy or
        /// to abolish an active one, and says which in its explanation.
        /// </summary>
        private void OnPolicySelect(FakeKingdomPolicy? policy)
        {
            if (CurrentSelectedPolicy != null)
            {
                CurrentSelectedPolicy.IsSelected = false;
            }

            CurrentSelectedPolicy = policy;
            if (policy != null)
            {
                policy.IsSelected = true;
                ProposeActionExplanationText = ActivePolicies.Contains(policy)
                    ? "Consider abolishing this policy"
                    : "Consider enacting this policy";
            }

            IsAcceptableItemSelected = policy != null;
        }
    }

    /// <summary>
    /// A policy: its name, its description, its effects, one line each, and the title of the
    /// support bar, which the game words by whether the policy is active (KingdomPolicyItemVM,
    /// read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Policies.KingdomPolicyItemVM")]
    internal sealed class FakeKingdomPolicy : FakeKingdomItem
    {
        private readonly Action<FakeKingdomPolicy> _onSelect;

        public FakeKingdomPolicy(Action<FakeKingdomPolicy> onSelect, string name)
        {
            _onSelect = onSelect;
            Name = name;
        }

        public string Name { get; set; }

        public string Explanation { get; set; } = string.Empty;

        public List<FakeStringItemWithHint> PolicyEffectList { get; } = new List<FakeStringItemWithHint>();

        /// <summary>The game's: "Support for abolishing" on an active policy, else "Support for enacting".</summary>
        public string PolicyAcceptanceText { get; set; } = string.Empty;

        public override void OnSelect() => _onSelect(this);
    }

    /// <summary>
    /// The Armies tab: the kingdom's armies, and create or manage, disband and show on map. The
    /// game words the first button "Create Army", or "Manage Army" while you lead one.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Armies.KingdomArmyVM")]
    internal sealed class FakeKingdomArmies : FakeKingdomTab
    {
        public FakeKingdomArmies()
            : base("No Army Selected")
        {
        }

        public List<FakeKingdomArmy> Armies { get; } = new List<FakeKingdomArmy>();

        public FakeKingdomArmy? CurrentSelectedArmy { get; set; }

        public string CreateArmyText { get; set; } = "Create Army";

        public bool CanCreateArmy { get; set; } = true;

        public FakeHint CreateArmyHint { get; } = new FakeHint();

        public string ManageText { get; set; } = "Manage";

        /// <summary>The game's line over Manage, which shows for your own army only.</summary>
        public string ManageActionExplanationText { get; set; } = "Manage your army";

        public bool CanManageCurrentArmy { get; set; }

        public FakeHint ManageArmyHint { get; } = new FakeHint();

        public string DisbandText { get; set; } = "Disband";

        /// <summary>The game's line over Disband, which shows for another's army only.</summary>
        public string DisbandActionExplanationText { get; set; } = "Force this army to disband";

        public int DisbandCost { get; set; } = 100;

        public bool CanDisbandCurrentArmy { get; set; } = true;

        public FakeHint DisbandHint { get; } = new FakeHint();

        /// <summary>The map button is an icon: its hover names it.</summary>
        public FakeHint ShowOnMapHint { get; } = new FakeHint("Show on map");

        public bool CanShowLocationOfCurrentArmy { get; set; } = true;

        /// <summary>The panel's heading over the army's parties, the game's "Parties".</summary>
        public string PartiesText { get; set; } = "Parties";

        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        public void ExecuteManageArmy() => Pressed.Add($"Manage {CurrentSelectedArmy?.ArmyName}");

        public void ExecuteDisbandCurrentArmy() => Pressed.Add($"Disband {CurrentSelectedArmy?.ArmyName}");

        public void ExecuteShowOnMap() => Pressed.Add($"Show {CurrentSelectedArmy?.ArmyName}");

        [OnlyInTheFake]
        public FakeKingdomArmy Add(string name, string leader, int parties, int strength, int cohesion, string location, string behavior)
        {
            var army = new FakeKingdomArmy(OnArmySelection, name)
            {
                Leader = new FakeHeroVM(leader),
                Strength = strength,
                Cohesion = cohesion,
                Location = location,
                Behavior = behavior,
            };
            army.WithParties(Enumerable.Range(1, parties).Select(index => $"party {index}").ToArray());
            Armies.Add(army);
            if (CurrentSelectedArmy == null)
            {
                OnArmySelection(army);
            }

            return army;
        }

        private void OnArmySelection(FakeKingdomArmy army)
        {
            if (CurrentSelectedArmy != null)
            {
                CurrentSelectedArmy.IsSelected = false;
            }

            CurrentSelectedArmy = army;
            army.IsSelected = true;
            IsAcceptableItemSelected = true;
        }
    }

    /// <summary>
    /// An army: its leader, its parties, its men, its cohesion, its ships, where it is and what
    /// it does. The game words the panel's labels itself: "Men Count: 450", "Cohesion: 80" and
    /// "Ships: 3" (KingdomArmyItemVM, read from the game's code and strings, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Armies.KingdomArmyItemVM")]
    internal sealed class FakeKingdomArmy : FakeKingdomItem
    {
        private readonly Action<FakeKingdomArmy> _onSelect;

        public FakeKingdomArmy(Action<FakeKingdomArmy> onSelect, string name)
        {
            _onSelect = onSelect;
            ArmyName = name;
        }

        public string ArmyName { get; set; }

        public FakeHeroVM? Leader { get; set; }

        public List<FakeKingdomArmyParty> Parties { get; } = new List<FakeKingdomArmyParty>();

        /// <summary>The game's: the number of the army's parties, as the row's Parties column shows it.</summary>
        public int LordCount { get; set; }

        public int Strength { get; set; }

        public string StrengthLabel => $"Men Count: {Strength}";

        public int Cohesion { get; set; }

        public string CohesionLabel => $"Cohesion: {Cohesion}";

        /// <summary>The game's: the ships of all the army's parties, none without the naval expansion.</summary>
        public int ShipCount { get; set; }

        public string ShipCountLabel => $"Ships: {ShipCount}";

        public string Location { get; set; } = string.Empty;

        /// <summary>The game writes it with links, as in "Besieging &lt;a href=...&gt;Pravend&lt;/a&gt;".</summary>
        public string Behavior { get; set; } = string.Empty;

        public bool IsMainArmy { get; set; }

        public override void OnSelect() => _onSelect(this);

        /// <summary>The army's parties by name, and their count as the game keeps it.</summary>
        [OnlyInTheFake]
        public FakeKingdomArmy WithParties(params string[] names)
        {
            Parties.Clear();
            Parties.AddRange(names.Select(name => new FakeKingdomArmyParty(name)));
            LordCount = names.Length;
            return this;
        }
    }

    /// <summary>A party of an army, as the army's panel names it under its picture.</summary>
    [StandsFor(KingdomTypes.Management + "Armies.KingdomArmyPartyItemVM")]
    internal sealed class FakeKingdomArmyParty
    {
        private readonly FakeLedParty _party;

        public FakeKingdomArmyParty(string name)
        {
            Name = name;
            _party = new FakeLedParty(name);
        }

        public string Name { get; set; }
    }

    /// <summary>A party as the game keeps it behind its picture: what the tooltip is about, and its leader, whose page a click opens.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Party.MobileParty")]
    internal sealed class FakeLedParty
    {
        [OnlyInTheFake]
        private readonly string _name;

        public FakeLedParty(string name)
        {
            _name = "The troops of " + name;
            LeaderHero = new FakeHeroOfAClan("the leader of " + name, clan: string.Empty);
        }

        public FakeHeroOfAClan? LeaderHero { get; }

        public override string ToString() => _name;
    }

    /// <summary>
    /// The Diplomacy tab: the kingdoms at war with yours, those at peace, the war strategy of a
    /// war you rule, and the proposals on the selected kingdom.
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomDiplomacyVM")]
    internal sealed class FakeKingdomDiplomacy : FakeKingdomTab
    {
        public FakeKingdomDiplomacy()
            : base("No War Selected")
        {
        }

        public string PlayerWarsText { get; set; } = "At War";

        public List<FakeKingdomWar> PlayerWars { get; } = new List<FakeKingdomWar>();

        public string NumOfPlayerWarsText => $"({PlayerWars.Count})";

        public string PlayerTrucesText { get; set; } = "At Peace";

        public List<FakeKingdomTruce> PlayerTruces { get; } = new List<FakeKingdomTruce>();

        public string NumOfPlayerTrucesText => $"({PlayerTruces.Count})";

        public FakeKingdomDiplomacyItem? CurrentSelectedDiplomacyItem { get; set; }

        /// <summary>The game sets it when a war is selected, and clears it for a kingdom at peace.</summary>
        public bool IsWar => CurrentSelectedDiplomacyItem is FakeKingdomWar;

        public string BehaviorSelectionTitle { get; set; } = "War Strategy";

        public FakeSelector BehaviorSelection { get; } = new FakeSelector(0, "Balanced", "Defensive", "Offensive");

        public List<FakeDiplomacyAction> Actions { get; } = new List<FakeDiplomacyAction>();

        /// <summary>The name of the trade agreement's icon, on hover.</summary>
        public FakeHint TradeAgreementHint { get; } = new FakeHint("Trade Agreement");

        /// <summary>The name of the alliance's icon, on hover.</summary>
        public FakeHint AllianceHint { get; } = new FakeHint("Alliance");

        /// <summary>The war icon's name on hover, on a war's row and in the panel's title.</summary>
        public FakeHint WarHint { get; } = new FakeHint("At War");

        /// <summary>The peace icon's name on hover, on a row at peace and in the panel's title.</summary>
        public FakeHint PeaceHint { get; } = new FakeHint("At Peace");

        /// <summary>
        /// The tribute icon's name on a row at peace, from the other kingdom's side: it receives
        /// your kingdom's tribute while the row's TributePaid is above nought, and pays it while
        /// below (KingdomDiplomacyVM and TruceTuple, read from the game's code and the screen's
        /// prefab, v1.5.7).
        /// </summary>
        public FakeHint ReceivingTributeHint { get; } = new FakeHint("Receiving Tribute from Vlandia");

        public FakeHint PayingTributeHint { get; } = new FakeHint("Paying Tribute to Vlandia");

        /// <summary>The names of the two toggles beside the bars, icons shown while a war is selected.</summary>
        public FakeHint ShowStatBarsHint { get; } = new FakeHint("Show kingdom comparison bars");

        public FakeHint ShowWarLogsHint { get; } = new FakeHint("Show recent events in this war");

        /// <summary>
        /// As the game's: the bars show at first, and the war's recent events in their place once
        /// chosen. Browsing another kingdom leaves the choice as it is.
        /// </summary>
        public bool IsDisplayingWarLogs { get; set; }

        public bool IsDisplayingStatComparisons { get; set; } = true;

        [OnlyInTheFake]
        public FakeKingdomWar AddWar(string enemy, string leader, string days)
        {
            var war = new FakeKingdomWar(OnDiplomacyItemSelection, enemy, leader)
            {
                NumberOfDaysSinceWarBegan = days,
            };
            PlayerWars.Add(war);
            if (CurrentSelectedDiplomacyItem == null)
            {
                OnDiplomacyItemSelection(war);
            }

            return war;
        }

        [OnlyInTheFake]
        public FakeKingdomTruce AddTruce(string kingdom, string leader)
        {
            var truce = new FakeKingdomTruce(OnDiplomacyItemSelection, kingdom, leader);
            PlayerTruces.Add(truce);
            if (CurrentSelectedDiplomacyItem == null)
            {
                OnDiplomacyItemSelection(truce);
            }

            return truce;
        }

        private void OnDiplomacyItemSelection(FakeKingdomDiplomacyItem item)
        {
            if (CurrentSelectedDiplomacyItem != null)
            {
                CurrentSelectedDiplomacyItem.IsSelected = false;
            }

            CurrentSelectedDiplomacyItem = item;
            item.IsSelected = true;
            IsAcceptableItemSelected = true;
        }

        private void ExecuteShowWarLogs()
        {
            IsDisplayingWarLogs = true;
            IsDisplayingStatComparisons = false;
        }

        private void ExecuteShowStatComparisons()
        {
            IsDisplayingWarLogs = false;
            IsDisplayingStatComparisons = true;
        }
    }

    /// <summary>
    /// Your kingdom and another, yours first: each with its leader, its clans and the tribute it
    /// pays; the bars that compare them; and the other kingdom's other wars, trade agreements and
    /// alliances, each shown while it has any (KingdomDiplomacyItemVM, read from the game's code,
    /// v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomDiplomacyItemVM")]
    internal abstract class FakeKingdomDiplomacyItem : FakeKingdomItem
    {
        protected FakeKingdomDiplomacyItem(string kingdom, string leader)
        {
            Faction2Name = kingdom;
            Faction2Leader = new FakeHeroVM(leader);
        }

        public string Faction1Name { get; set; } = "Vlandia";

        public string Faction2Name { get; set; }

        public FakeHeroVM Faction1Leader { get; set; } = new FakeHeroVM("Derthert");

        public FakeHeroVM Faction2Leader { get; set; }

        /// <summary>Each kingdom's clans, banners named on hover.</summary>
        public List<FakeDiplomacyFaction> Faction1OwnedClans { get; } = new List<FakeDiplomacyFaction>();

        public List<FakeDiplomacyFaction> Faction2OwnedClans { get; } = new List<FakeDiplomacyFaction>();

        /// <summary>What your kingdom pays, as in "Paying 50 (coin) per day, 20 days remaining."; empty when nothing.</summary>
        public string Faction1TributeText { get; set; } = string.Empty;

        /// <summary>What the other kingdom pays yours, worded the same; empty when nothing.</summary>
        public string Faction2TributeText { get; set; } = string.Empty;

        /// <summary>What the mouse shows over each of the two: who pays whom, and an empty hint where nothing is paid.</summary>
        public FakeHint Faction1TributeHint { get; } = new FakeHint();

        public FakeHint Faction2TributeHint { get; } = new FakeHint();

        public List<FakeWarStat> Stats { get; } = new List<FakeWarStat>();

        public List<FakeDiplomacyFaction> Faction2OtherTradeAgreements { get; } = new List<FakeDiplomacyFaction>();

        public List<FakeDiplomacyFaction> Faction2OtherWars { get; } = new List<FakeDiplomacyFaction>();

        public List<FakeDiplomacyFaction> Faction2OtherAlliances { get; } = new List<FakeDiplomacyFaction>();

        public bool IsFaction2OtherTradeAgreementsVisible => Faction2OtherTradeAgreements.Count > 0;

        public bool IsFaction2OtherWarsVisible => Faction2OtherWars.Count > 0;

        public bool IsFaction2OtherAlliancesVisible => Faction2OtherAlliances.Count > 0;
    }

    /// <summary>A war: how long it lasts, its recent events, and whether you may set its strategy.</summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomWarItemVM")]
    internal sealed class FakeKingdomWar : FakeKingdomDiplomacyItem
    {
        private readonly Action<FakeKingdomWar> _onSelect;

        public FakeKingdomWar(Action<FakeKingdomWar> onSelect, string kingdom, string leader)
            : base(kingdom, leader)
        {
            _onSelect = onSelect;
        }

        /// <summary>The game's, as in "For 32 days".</summary>
        public string NumberOfDaysSinceWarBegan { get; set; } = string.Empty;

        /// <summary>Only the ruler sets a war's strategy (read from the game's code, v1.5.7).</summary>
        public bool IsBehaviorSelectionEnabled { get; set; }

        public List<FakeWarLogEntry> WarLog { get; } = new List<FakeWarLogEntry>();

        public override void OnSelect() => _onSelect(this);
    }

    /// <summary>
    /// A kingdom at peace with yours, with an alliance or a trade agreement and when it ends, in
    /// the game's words: "Expires in 30 days." (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomTruceItemVM")]
    internal sealed class FakeKingdomTruce : FakeKingdomDiplomacyItem
    {
        private readonly Action<FakeKingdomDiplomacyItem> _onSelection;

        public FakeKingdomTruce(Action<FakeKingdomDiplomacyItem> onSelection, string kingdom, string leader)
            : base(kingdom, leader)
        {
            _onSelection = onSelection;
        }

        /// <summary>The game's: the daily tribute your kingdom pays this one, below nought when this one pays yours.</summary>
        public int TributePaid { get; set; }

        public bool HasAlliance { get; set; }

        public string AllianceEndTimeStr { get; set; } = string.Empty;

        public bool HasTradeAgreement { get; set; }

        public string TradeAgreementEndTimeStr { get; set; } = string.Empty;

        public override void OnSelect() => _onSelection(this);
    }

    /// <summary>A kingdom or a clan in the diplomacy panel: a banner, named on hover.</summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomDiplomacyFactionItemVM")]
    internal sealed class FakeDiplomacyFaction
    {
        public FakeDiplomacyFaction(string name)
        {
            Hint = new FakeHint(name);
        }

        public FakeHint Hint { get; }
    }

    /// <summary>A bar that compares the two kingdoms, a number at either end of it.</summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomWarComparableStatVM")]
    internal sealed class FakeWarStat
    {
        public FakeWarStat(string name, int faction1Value, int faction2Value)
        {
            Name = name;
            Faction1Value = faction1Value;
            Faction2Value = faction2Value;
        }

        public string Name { get; set; }

        public int Faction1Value { get; set; }

        public int Faction2Value { get; set; }

        /// <summary>
        /// What the mouse shows over either end of the bar, on some bars only: the towns and the
        /// castles of a kingdom at peace, and what makes up the progress of a war.
        /// </summary>
        public FakeBasicTooltip? Faction1Hint { get; set; }

        public FakeBasicTooltip? Faction2Hint { get; set; }
    }

    /// <summary>A recent event of a war, and when it happened.</summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomWarLogItemVM")]
    internal sealed class FakeWarLogEntry
    {
        public FakeWarLogEntry(string text, string time)
        {
            WarLogText = text;
            WarLogTimeText = time;
        }

        public string WarLogText { get; set; }

        public string WarLogTimeText { get; set; }
    }

    /// <summary>
    /// A proposal on the selected kingdom. The game names each button "Propose", or "Enact" in a
    /// kingdom of one clan, and tells them apart by the explanation above it: "Consider making
    /// peace (Low support)".
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Diplomacy.KingdomDiplomacyProposalActionItemVM")]
    internal sealed class FakeDiplomacyAction
    {
        public FakeDiplomacyAction(string name, string explanation, int influenceCost)
        {
            Name = name;
            Explanation = explanation;
            InfluenceCost = influenceCost;
        }

        public string Name { get; set; }

        public string Explanation { get; set; }

        public int InfluenceCost { get; set; }

        public bool IsEnabled { get; set; } = true;

        public FakeHint Hint { get; } = new FakeHint();

        [OnlyInTheFake]
        public int Runs { get; private set; }

        public void ExecuteAction() => Runs++;
    }

    /// <summary>The election popup's host: open while a decision waits for you.</summary>
    [StandsFor(KingdomTypes.Management + "Decisions.KingdomDecisionsVM")]
    internal sealed class FakeKingdomDecisions
    {
        public bool IsActive { get; set; }

        public FakeDecision? CurrentDecision { get; set; }
    }

    /// <summary>
    /// A decision of the kingdom: its title and description, your influence, its options, and
    /// whether it can be closed now, with the game's reason when not. Its kind says which panel
    /// the popup shows on its left: none for kind 0, as here; the fakes of the ten panels are
    /// built on this one (FakeDecisionPanels.cs).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Decisions.ItemTypes.DecisionItemBaseVM")]
    internal class FakeDecision
    {
        /// <summary>The kind of the decision, as the constructor of the game's view model for it sets it (read from the game's code, v1.5.7).</summary>
        public int DecisionType { get; set; }

        public string TitleText { get; set; } = "Declare War on Battania";

        public string DescriptionText { get; set; } = "Vlandia is considering declaring war on Battania.";

        public string TotalInfluenceText { get; set; } = "Total Influence: 300";

        public string InfluenceCostText { get; set; } = string.Empty;

        public string RelationChangeText { get; set; } = string.Empty;

        public bool IsPlayerSupporter { get; set; } = true;

        public bool CanEndDecision { get; set; }

        public string DoneText => "Done";

        /// <summary>
        /// Why the vote cannot end yet: a supporter owes a strength beside the option, a ruler the
        /// option alone (DecisionItemBaseVM.RefreshCanEndDecision, read from the game's code, v1.5.7).
        /// </summary>
        public FakeHint EndDecisionHint => new FakeHint(IsPlayerSupporter
            ? "You need to select an outcome and how much you want to support that outcome."
            : "You need to select an outcome.");

        public List<FakeDecisionOption> DecisionOptionsList { get; } = new List<FakeDecisionOption>();
    }

    /// <summary>How strongly a supporter backs an option, as the game numbers it (Supporter.SupportWeights).</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Election.Supporter+SupportWeights")]
    internal enum FakeSupportWeight
    {
        Choose,
        StayNeutral,
        SlightlyFavor,
        StronglyFavor,
        FullyPush,
    }

    /// <summary>
    /// An option of a decision: its name and description, its chance, its sponsor with the
    /// picture of the weight the sponsor puts behind it, its other supporters, and what each of
    /// the three strengths of support costs. Choosing a strength sets the weight, as the game's
    /// buttons do (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Decisions.DecisionOptionVM")]
    internal sealed class FakeDecisionOption
    {
        public FakeDecisionOption(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public string Description { get; set; } = string.Empty;

        public string WinPercentageStr { get; set; } = string.Empty;

        public FakeHeroVM? Sponsor { get; set; }

        public string SponsorWeightImagePath { get; set; } = string.Empty;

        public List<FakeDecisionSupporter> SupportersOfThisOption { get; } = new List<FakeDecisionSupporter>();

        public bool IsSelected { get; set; }

        public bool CanBeChosen { get; set; } = true;

        public FakeHint OptionHint { get; } = new FakeHint();

        public bool IsOptionForAbstain { get; set; }

        public FakeSupportWeight CurrentSupportWeight { get; set; }

        public string SupportOption1Text { get; set; } = "20";

        public string SupportOption2Text { get; set; } = "40";

        public string SupportOption3Text { get; set; } = "60";

        public bool IsSupportOption1Enabled { get; set; } = true;

        public bool IsSupportOption2Enabled { get; set; } = true;

        public bool IsSupportOption3Enabled { get; set; } = true;

        [OnlyInTheFake]
        public int Selections { get; private set; }

        /// <summary>What the game does at a choice of this option, for a test that plays the popup.</summary>
        [OnlyInTheFake]
        public System.Action? Chosen { get; set; }

        public void ExecuteSelection()
        {
            Selections++;
            Chosen?.Invoke();
        }

        public void OnSupportStrengthChange(int index) => CurrentSupportWeight = FakeSupportWeight.SlightlyFavor + index;
    }

    /// <summary>
    /// A supporter of an option, as the option's card shows one: a portrait, with the picture of
    /// the weight the supporter puts behind the option (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(KingdomTypes.Management + "Decisions.DecisionSupporterVM")]
    internal sealed class FakeDecisionSupporter
    {
        public FakeDecisionSupporter(string name, int weight)
            : this(name, Weight(weight))
        {
        }

        public FakeDecisionSupporter(string name, string supportWeightImagePath)
        {
            Name = name;
            SupportWeightImagePath = supportWeightImagePath;
        }

        public string Name { get; }

        public string SupportWeightImagePath { get; }

        /// <summary>
        /// The game's picture of a weight: 1 for slightly favor, 2 for strongly favor, 3 for
        /// fully push (DecisionSupporterVM.GetSupporterWeightImagePath, v1.5.7).
        /// </summary>
        [OnlyInTheFake]
        public static string Weight(int weight) => $"SPKingdom\\voter_strength{weight}";
    }

    /// <summary>The ruler's popup for giving a fief away: the kingdom's clans, one of them chosen.</summary>
    [StandsFor(KingdomTypes.Management + "KingdomGiftFiefPopupVM")]
    internal sealed class FakeGiftFief
    {
        public bool IsOpen { get; set; }

        public string TitleText { get; set; } = "Gift Settlement";

        public string GiftText { get; set; } = "Gift";

        public bool IsAnyClanSelected => CurrentSelectedClan != null;

        public List<FakeKingdomClan> Clans { get; } = new List<FakeKingdomClan>();

        public FakeKingdomClan? CurrentSelectedClan { get; set; }

        [OnlyInTheFake]
        public FakeKingdomClan Add(string name, int fiefs, int members, int influence)
        {
            var clan = FakeKingdomClan.Of(OnClanSelection, name, 0, 1, members, fiefs, influence);
            Clans.Add(clan);
            return clan;
        }

        private void OnClanSelection(FakeKingdomClan clan) => CurrentSelectedClan = FakeKingdomClan.Choose(CurrentSelectedClan, clan);
    }

    /// <summary>
    /// The army management screen: the army's strength and cost, the parties in it and those
    /// that could join, and, while you lead an army, its cohesion boost and its disbanding.
    /// </summary>
    [StandsFor(KingdomTypes.ArmyManagement + "ArmyManagementVM")]
    internal sealed class FakeArmyManagement
    {
        public string TitleText { get; set; } = "Army Management";

        /// <summary>The game's label, with its colon and a space: "Strength: ".</summary>
        public string TotalStrengthText { get; set; } = "Strength: ";

        public int TotalStrength { get; set; }

        public int TotalCost { get; set; }

        /// <summary>The game's label, with its colon and a space: "Total Cost: ".</summary>
        public string TotalCostText { get; set; } = "Total Cost: ";

        /// <summary>The cost over your influence, as the game writes it: "36 / 250".</summary>
        public string TotalCostNumbersText { get; set; } = string.Empty;

        public List<FakeArmyParty> PartiesInCart { get; } = new List<FakeArmyParty>();

        public List<FakeArmyParty> PartyList { get; } = new List<FakeArmyParty>();

        public bool PlayerHasArmy { get; set; }

        public string BoostTitleText { get; set; } = "Boost Cohesion";

        public int Cohesion { get; set; }

        public int NewCohesion { get; set; }

        /// <summary>The game's label, with its colon: "Cohesion:".</summary>
        public string CohesionText { get; set; } = "Cohesion:";

        /// <summary>The boost button's text: "+10".</summary>
        public string CohesionBoostAmountText { get; set; } = "+10";

        public int CohesionBoostCost { get; set; }

        public bool CanBoostCohesion { get; set; } = true;

        public FakeHint BoostCohesionHint { get; } = new FakeHint();

        public string DisbandArmyText { get; set; } = "Disband Army";

        public bool CanDisbandArmy { get; set; } = true;

        public FakeHint DisbandArmyHint { get; } = new FakeHint();

        /// <summary>Whether the game's Done, on Enter, would create or change the army.</summary>
        public bool CanConfirm { get; set; } = true;

        public string DoneText => "Done";

        /// <summary>Done's hover while the game greys it out: the game's reason.</summary>
        public FakeHint DoneHint { get; } = new FakeHint();

        [OnlyInTheFake]
        public List<string> Pressed { get; } = new List<string>();

        public void ExecuteBoostCohesionManual() => Pressed.Add(BoostTitleText);

        public void ExecuteDisbandArmy() => Pressed.Add(DisbandArmyText);
    }

    /// <summary>
    /// A party of the army management screen, in the army or free to join: its leader's name,
    /// and the party's name after it, "Aldric's Party".
    /// </summary>
    [StandsFor(KingdomTypes.ArmyManagement + "ArmyManagementItemVM")]
    internal sealed class FakeArmyParty
    {
#pragma warning disable CS0414 // mirrors the real type: only the mod reads it, by reflection
        private string? _eligibilityReason;
#pragma warning restore CS0414

        public FakeArmyParty(string leader, int strength, int cost, string distance)
        {
            LeaderNameText = leader;
            NameText = $"{leader}'s Party";
            Strength = strength;
            Cost = cost;
            DistanceText = distance;
            _eligibilityReason = null;
        }

        public string NameText { get; set; }

        public string LeaderNameText { get; set; }

        public int Strength { get; set; }

        public int ShipCount { get; set; }

        public bool IsCostRelevant { get; set; } = true;

        public int Cost { get; set; }

        public string DistanceText { get; set; }

        public bool IsMainHero { get; set; }

        public bool IsInCart { get; set; }

        public bool IsTransferDisabled { get; set; }

        public bool IsEligible { get; set; } = true;

        [OnlyInTheFake]
        public int Runs { get; private set; }

        /// <summary>The cards of the army the party joins and leaves; without them a run is only counted.</summary>
        [OnlyInTheFake]
        public List<FakeArmyParty>? Army { get; set; }

        /// <summary>As the game's eligibility check: the party cannot join, and its hover says why.</summary>
        [OnlyInTheFake]
        public void CannotJoin(string reason)
        {
            IsEligible = false;
            _eligibilityReason = reason;
        }

        /// <summary>
        /// As the game's: a party that joins gets a card in the army and keeps its row in the
        /// list of parties, and one that leaves loses the card (OnAddToCart and OnRemove of
        /// ArmyManagementVM, read from the game's code, v1.5.7).
        /// </summary>
        public void ExecuteAction()
        {
            Runs++;
            if (Army == null)
            {
                return;
            }

            IsInCart = !IsInCart;
            if (IsInCart)
            {
                Army.Add(this);
            }
            else
            {
                Army.Remove(this);
            }
        }
    }
}
