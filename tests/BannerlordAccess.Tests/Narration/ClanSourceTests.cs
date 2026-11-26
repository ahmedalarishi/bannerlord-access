using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The clan screen against v1.5.7 (fakes with the game's member names). Round 90 (user
    /// design): the list mirrors the sighted left lists, browsing a row selects it the way
    /// a sighted click does, Right opens the row's right-hand panel (its details and every
    /// button it has) and Left returns to the row. The clan's actions act on the tab's
    /// CURRENT selection (ClanMembersVM.OnTalkWithMember reads CurrentSelectedMember, the
    /// parties' leader and role popups read CurrentSelectedParty), so every action selects
    /// its row first. Party roles are assigned through the card popup the role button opens.
    /// </summary>
    public class ClanSourceTests
    {
        private sealed class FakeHint
        {
            public string? HintText { get; set; }
        }

        private sealed class FakePartyMember
        {
            public string Name { get; set; } = string.Empty;
        }

        private sealed class FakeRole
        {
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

            public int Toggles { get; private set; }

            public FakeParty? SelectedAtToggle { get; private set; }

            public void ExecuteToggleRoleSelection()
            {
                Toggles++;
                SelectedAtToggle = _party.Tab.CurrentSelectedParty;
            }
        }

        private sealed class FakeParty
        {
            public FakeParty(FakePartiesTab tab, string name)
            {
                Tab = tab;
                Name = name;
            }

            public FakePartiesTab Tab { get; }

            public string Name { get; }

            public string PartySizeText { get; set; } = "12";

            public string PartyLocationText { get; set; } = "Near Galend";

            public bool IsInArmy { get; set; }

            public string InArmyText { get; set; } = "In Derthert's army";

            public int InfantryCount { get; set; } = 8;

            public int RangedCount { get; set; } = 3;

            public int CavalryCount { get; set; } = 1;

            public int HorseArcherCount { get; set; }

            public bool IsMembersAndRolesVisible { get; set; } = true;

            public string MembersText { get; set; } = "Members";

            public string RolesText { get; set; } = "Roles";

            public List<FakePartyMember> HeroMembers { get; } = new List<FakePartyMember>();

            public bool IsChangeLeaderVisible { get; set; } = true;

            public bool IsChangeLeaderEnabled { get; set; } = true;

            public FakeHint ChangeLeaderHint { get; } = new FakeHint { HintText = "Change the party leader" };

            public bool AreCommandControlsVisible { get; set; } = true;

            public bool CanUseActions { get; set; } = true;

            public FakeHint ActionsDisabledHint { get; } = new FakeHint();

            public bool AllowRaiding { get; set; }

            public string AllowRaidingText { get; set; } = "Allow raiding villages";

            public bool MayJoinOtherArmies { get; set; } = true;

            public string MayJoinOtherArmiesText { get; set; } = "Allow joining other armies";

            public bool DonateTroopsToGarrisons { get; set; }

            public string DonateTroopsToGarrisonsText { get; set; } = "Allow donating troops to garrisons";

            public List<FakeRole> Roles { get; } = new List<FakeRole>();

            public FakeParty? SelectedAtChangeLeader { get; private set; }

            public int ChangeLeaderCalls { get; private set; }

            public void OnPartySelection() => Tab.CurrentSelectedParty = this;

            public void ExecuteChangeLeader()
            {
                ChangeLeaderCalls++;
                SelectedAtChangeLeader = Tab.CurrentSelectedParty;
            }
        }

        private sealed class FakePartiesTab
        {
            public List<FakeParty> Parties { get; } = new List<FakeParty>();

            public List<FakeParty> Caravans { get; } = new List<FakeParty>();

            public List<FakeParty> Garrisons { get; } = new List<FakeParty>();

            public string PartiesText { get; set; } = "Parties (2/3)";

            public string CreateNewPartyText { get; set; } = "Create New Party";

            public bool CanCreateNewParty { get; set; } = true;

            public FakeHint CreateNewPartyActionHint { get; } = new FakeHint();

            public int CreateNewPartyCalls { get; private set; }

            public FakeParty? CurrentSelectedParty { get; set; }

            public void ExecuteCreateNewParty() => CreateNewPartyCalls++;
        }

        private sealed class FakeSkill
        {
            public string SkillId { get; set; } = string.Empty;

            public int SkillValue { get; set; }
        }

        private sealed class FakeTrait
        {
            public string TraitId { get; set; } = string.Empty;

            public int Value { get; set; }
        }

        private sealed class FakeLord
        {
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

            public bool IsTalkVisible { get; set; } = true;

            public bool IsTalkEnabled { get; set; } = true;

            public FakeHint TalkHint { get; } = new FakeHint { HintText = "Start a conversation with this clan member." };

            public bool IsRecallVisible { get; set; }

            public bool IsRecallEnabled { get; set; } = true;

            public FakeHint RecallHint { get; } = new FakeHint();

            public bool CanShowLocationOfHero { get; set; }

            public bool IsFamilyMember { get; set; }

            public List<FakeSkill> Skills { get; } = new List<FakeSkill>();

            public List<FakeTrait> Traits { get; } = new List<FakeTrait>();

            public FakeLord? SelectedAtTalk { get; private set; }

            public int TalkCalls { get; private set; }

            public int RecallCalls { get; private set; }

            public void OnCharacterSelect() => _tab.CurrentSelectedMember = this;

            public void ExecuteTalk()
            {
                TalkCalls++;
                SelectedAtTalk = _tab.CurrentSelectedMember;
            }

            public void ExecuteRecall() => RecallCalls++;
        }

        private sealed class FakeMembersTab
        {
            public List<FakeLord> Family { get; } = new List<FakeLord>();

            public List<FakeLord> Companions { get; } = new List<FakeLord>();

            public string FamilyText { get; set; } = "Family (2)";

            public string TraitsText { get; set; } = "Traits";

            public string SkillsText { get; set; } = "Skills";

            public FakeLord? CurrentSelectedMember { get; set; }
        }

        private sealed class FakeHeroVM
        {
            public string NameText { get; set; } = string.Empty;
        }

        private sealed class FakeProperty
        {
            public string Name { get; set; } = string.Empty;

            public string Value { get; set; } = string.Empty;

            public int ChangeAmount { get; set; }
        }

        private sealed class FakeFief
        {
            private readonly FakeFiefsTab _tab;

            public FakeFief(FakeFiefsTab tab, string name)
            {
                _tab = tab;
                Name = name;
            }

            public string Name { get; }

            public bool HasGovernor { get; set; }

            public FakeHeroVM? Governor { get; set; }

            public List<FakeProperty> ItemProperties { get; } = new List<FakeProperty>();

            public bool IsSendMembersEnabled { get; set; } = true;

            public FakeHint SendMembersHint { get; } = new FakeHint();

            public void OnSettlementSelection() => _tab.CurrentSelectedFief = this;
        }

        private sealed class FakeFiefsTab
        {
            public List<FakeFief> Settlements { get; } = new List<FakeFief>();

            public List<FakeFief> Castles { get; } = new List<FakeFief>();

            public string GovernorText { get; set; } = "Governor";

            public string NoGovernorText { get; set; } = "No Governor";

            public string GovernorActionText { get; set; } = "Assign Governor";

            public bool CanChangeGovernorOfCurrentFief { get; set; } = true;

            public FakeHint GovernorActionHint { get; } = new FakeHint();

            public FakeFief? CurrentSelectedFief { get; set; }

            public FakeFief? SelectedAtAssign { get; private set; }

            public void ExecuteAssignGovernor() => SelectedAtAssign = CurrentSelectedFief;
        }

        private sealed class FakeClan
        {
            public string Name { get; set; } = "dey Polmarc";

            public FakeMembersTab ClanMembers { get; } = new FakeMembersTab();

            public FakePartiesTab ClanParties { get; } = new FakePartiesTab();

            public FakeFiefsTab ClanFiefs { get; } = new FakeFiefsTab();

            public string TotalExpensesText { get; set; } = "Total Expenses ";

            public int TotalExpenses { get; set; } = -188;
        }

        private sealed class FakeCardProperty
        {
            public string Title { get; set; } = string.Empty;

            public string Value { get; set; } = string.Empty;
        }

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

            public int Selections { get; private set; }

            public void ExecuteSelect()
            {
                Selections++;
                IsSelected = true;
            }
        }

        private sealed class FakeCardPopup
        {
            public string Title { get; set; } = "Assign as Surgeon";

            public List<FakeCard> Items { get; } = new List<FakeCard>();
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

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

        private static List<string> Rows(ListSource source)
        {
            var rows = new List<string>();
            for (int i = 0; i < source.Count(); i++)
            {
                rows.Add(source.TextAt(i));
            }

            return rows;
        }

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
            gudra.Traits.Add(new FakeTrait { TraitId = "Mercy", Value = 1 });
            gudra.Skills.Add(new FakeSkill { SkillId = "OneHanded", SkillValue = 25 });
            gudra.Skills.Add(new FakeSkill { SkillId = "Medicine", SkillValue = 62 });
            clan.ClanMembers.Companions.Add(gudra);
            return gudra;
        }

        [Fact]
        public void TopRowsMirrorTheSightedLeftLists_AndTheRolesLiveInThePartyPanel()
        {
            var (clan, _, _, _, _) = PartyClan();
            Gudra(clan);
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Assert.Equal("Gudra, In your party", source.TextAt(IndexOf(source, "Gudra")));
            Assert.Equal("Polmarc's Party, 12, Near Galend", source.TextAt(IndexOf(source, "Polmarc's Party")));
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Assert.Equal(RowMarks.Heading, source.MarksAt!(IndexOf(source, "Finances")));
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            source.FocusAt!(IndexOf(source, "Polmarc's Party"));
            source.FocusAt!(IndexOf(source, "Gudra"));

            Assert.Same(main, clan.ClanParties.CurrentSelectedParty);
            Assert.Same(gudra, clan.ClanMembers.CurrentSelectedMember);
        }

        [Fact]
        public void RightOpensTheRowsPanel_AndLeftReturnsToThatRow()
        {
            var (clan, main, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            int partyRow = IndexOf(source, "Polmarc's Party");

            Assert.Equal("Polmarc's Party. Left goes back.", source.AdjustAt!(partyRow, +1));
            Assert.Same(main, clan.ClanParties.CurrentSelectedParty);
            Assert.Equal("Polmarc's Party, 12", source.TextAt(0));

            Assert.Equal(string.Empty, source.AdjustAt!(1, -1));
            Assert.Equal(partyRow, source.FocusIndexAfterRebuild!(1));
            Assert.Equal("Polmarc's Party, 12, Near Galend", source.TextAt(partyRow));
        }

        [Fact]
        public void LeftAtThePanelHeaderAlsoGoesBack()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Polmarc's Party");

            Assert.Equal(string.Empty, source.AdjustAt!(-1, -1));
            Assert.Equal("Polmarc's Party, 12, Near Galend", source.TextAt(source.FocusIndexAfterRebuild!(-1)));
        }

        [Fact]
        public void ARightPressThatOpensNothing_KeepsTheCursorWhereItWas()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Polmarc's Party");
            int scout = IndexOf(source, "Scout");

            Assert.Equal("Space opens the candidates for this role.", source.AdjustAt!(scout, +1));
            Assert.Equal(scout, source.FocusIndexAfterRebuild!(scout));
        }

        [Fact]
        public void ThePartyPanelReadsTheRightPanel()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Polmarc's Party");

            Assert.Equal(
                new[]
                {
                    "Polmarc's Party, 12",
                    "Infantry 8, Ranged 3, Cavalry 1, Horse archers 0",
                    "Members: Polmarc, Ellea",
                    "Roles",
                    "Surgeon: not assigned, Polmarc by default, +1% healing rate",
                    "Scout: Ellea, +6% spotting range, +2 track detection",
                    "Allow joining other armies: on",
                    "Allow raiding villages: off",
                    "Allow donating troops to garrisons: off",
                    "Change leader",
                },
                Rows(source));
        }

        [Fact]
        public void SpaceOnARoleRow_SelectsItsPartyFirst_ThenOpensTheGameCandidates()
        {
            var (clan, main, other, surgeon, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Polmarc's Party");
            clan.ClanParties.CurrentSelectedParty = other; // something else took the selection meanwhile

            source.ActivateAt(IndexOf(source, "Surgeon"));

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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Polmarc's Party");
            int raiding = IndexOf(source, "Allow raiding villages");

            Assert.Equal("Allow raiding villages: on", source.ActivateForResultAt!(raiding));
            Assert.True(main.AllowRaiding);

            main.CanUseActions = false;
            main.ActionsDisabledHint.HintText = "You cannot do this while in a siege.";
            Assert.True(source.IsDisabledAt(raiding));
            Assert.Equal("You cannot do this while in a siege.", source.DisabledReasonAt!(raiding));
        }

        [Fact]
        public void ChangeLeaderInThePanel_SelectsThePartyFirst()
        {
            var (clan, _, other, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Gudra's Party");
            clan.ClanParties.CurrentSelectedParty = null;

            source.ActivateAt(IndexOf(source, "Change leader"));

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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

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
                    "Mercy 1",
                    "Skills",
                    "One Handed 25",
                    "Medicine 62",
                },
                Rows(source));

            int recall = IndexOf(source, "Recall to your party");
            Assert.True(source.IsDisabledAt(recall));
            Assert.Equal("She is already on her way.", source.DisabledReasonAt!(recall));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Mercy 1")));
        }

        [Fact]
        public void TalkInTheMemberPanel_SelectsThemFirst()
        {
            var clan = new FakeClan();
            var aunt = new FakeLord(clan.ClanMembers, "Aunt Ira");
            var gudra = Gudra(clan);
            clan.ClanMembers.Family.Add(aunt);
            clan.ClanMembers.CurrentSelectedMember = aunt;
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Open(source, "Gudra");
            clan.ClanMembers.CurrentSelectedMember = aunt;

            source.ActivateAt(IndexOf(source, "Talk"));

            Assert.Same(gudra, gudra.SelectedAtTalk);
        }

        [Fact]
        public void TheFiefPanelReadsTheGovernorAndProperties_AndAssignsAGovernorForThatFief()
        {
            var clan = new FakeClan();
            var galend = new FakeFief(clan.ClanFiefs, "Galend");
            galend.ItemProperties.Add(new FakeProperty { Name = "Prosperity", Value = "3500", ChangeAmount = 2 });
            galend.ItemProperties.Add(new FakeProperty { Name = "Loyalty", Value = "54", ChangeAmount = -1 });
            var other = new FakeFief(clan.ClanFiefs, "Ocs Hall") { HasGovernor = true, Governor = new FakeHeroVM { NameText = "Ellea" } };
            clan.ClanFiefs.Settlements.Add(galend);
            clan.ClanFiefs.Castles.Add(other);
            clan.ClanFiefs.CurrentSelectedFief = other;
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Open(source, "Galend");
            Assert.Same(galend, clan.ClanFiefs.CurrentSelectedFief);
            Assert.Equal("Governor: No Governor", source.TextAt(IndexOf(source, "Governor")));
            Assert.Equal("Prosperity: 3500, up 2 daily", source.TextAt(IndexOf(source, "Prosperity")));
            Assert.Equal("Loyalty: 54, down 1 daily", source.TextAt(IndexOf(source, "Loyalty")));

            clan.ClanFiefs.CurrentSelectedFief = other;
            source.ActivateAt(IndexOf(source, "Assign Governor"));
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            int create = IndexOf(source, "Create New Party");

            Assert.True(create > IndexOf(source, "Gudra's Party"));
            source.ActivateAt(create);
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;
            Assert.Same(other, clan.ClanParties.CurrentSelectedParty);

            source.ActivateAt(IndexOf(source, "Polmarc's Party"));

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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            source.ActivateAt(IndexOf(source, "Brother Mar"));

            Assert.Same(brother, brother.SelectedAtTalk);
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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            int mainRow = IndexOf(source, "Polmarc's Party");
            Assert.Equal("No action here.", source.ActivationRefusalAt!(mainRow));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Parties (2/3)")));
            Assert.Null(source.ActivationRefusalAt!(IndexOf(source, "Gudra's Party")));
            Assert.Equal(0, main.ChangeLeaderCalls);
        }

        [Fact]
        public void ADisabledButtonSpeaksTheGameReason()
        {
            var (clan, _, other, _, _) = PartyClan();
            other.IsChangeLeaderEnabled = false;
            other.ChangeLeaderHint.HintText = "You cannot do this during a conversation.";
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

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
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(IndexOf(source, "Polmarc")));
            Assert.Equal(0, player.TalkCalls);
        }

        [Fact]
        public void AFinanceLabelWithATrailingSpaceJoinsCleanly()
        {
            ListSource source = KnownScreens.CreateClanSource(new FakeClan(), _log)!;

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

            ListSource source = KnownScreens.CreateClanCardSource(popup, _log)!;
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
            var navigator = new ListNavigator(KnownScreens.CreateClanCardSource(popup, _log)!);

            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed, "
                    + "Medicine 4. No relevant perks/effects, 1 of 1",
                navigator.MoveNext());
            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed",
                navigator.Activate().Announcement);
            Assert.Equal(0, polmarc.Selections);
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

            ListSource source = KnownScreens.CreateClanCardSource(popup, _log)!;
            var navigator = new ListNavigator(source);

            Assert.True(source.IsDisabledAt(0));
            Assert.Equal("This hero is not available right now.", source.DisabledReasonAt!(0));
            navigator.MoveNext();
            Assert.Equal("Brewery, 2 of 2", navigator.MoveNext());
            source.ActivateAt(1);
            Assert.Equal(1, workshop.Selections);
            Assert.Equal("Brewery, selected, 2 of 2", navigator.ReadCurrent());
        }
    }
}
