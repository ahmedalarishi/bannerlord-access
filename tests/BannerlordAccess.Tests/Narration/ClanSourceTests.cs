using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The clan screen against v1.5.7 (fakes with the game's member names). The clan's
    /// actions act on the tab's CURRENT selection (ClanMembersVM.OnTalkWithMember reads
    /// CurrentSelectedMember, the parties' leader and role popups read
    /// CurrentSelectedParty), so Space selects the row the way the sighted click does
    /// before acting. Party roles are assigned through the card popup the role button
    /// opens; Left and Right no longer cycle a candidate list (the list is gone).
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

            public FakeHint NotAssignedHint { get; } = new FakeHint { HintText = "Party leader is default for unassigned roles" };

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

            public bool IsChangeLeaderVisible { get; set; } = true;

            public bool IsChangeLeaderEnabled { get; set; } = true;

            public FakeHint ChangeLeaderHint { get; } = new FakeHint { HintText = "Change the party leader" };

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

            public FakeParty? CurrentSelectedParty { get; set; }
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

            public bool IsTalkVisible { get; set; } = true;

            public bool IsTalkEnabled { get; set; } = true;

            public FakeHint TalkHint { get; } = new FakeHint { HintText = "Talk" };

            public FakeLord? SelectedAtTalk { get; private set; }

            public int TalkCalls { get; private set; }

            public void OnCharacterSelect() => _tab.CurrentSelectedMember = this;

            public void ExecuteTalk()
            {
                TalkCalls++;
                SelectedAtTalk = _tab.CurrentSelectedMember;
            }
        }

        private sealed class FakeMembersTab
        {
            public List<FakeLord> Family { get; } = new List<FakeLord>();

            public List<FakeLord> Companions { get; } = new List<FakeLord>();

            public string FamilyText { get; set; } = "Family (2)";

            public FakeLord? CurrentSelectedMember { get; set; }
        }

        private sealed class FakeClan
        {
            public string Name { get; set; } = "dey Polmarc";

            public FakeMembersTab ClanMembers { get; } = new FakeMembersTab();

            public FakePartiesTab ClanParties { get; } = new FakePartiesTab();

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
            for (int i = 0; i < source.Count(); i++)
            {
                if (source.TextAt(i).StartsWith(start, System.StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new Xunit.Sdk.XunitException($"No row starts with '{start}'.");
        }

        private static (FakeClan Clan, FakeParty Main, FakeParty Other, FakeRole Surgeon, FakeRole Scout) PartyClan()
        {
            var clan = new FakeClan();
            var main = new FakeParty(clan.ClanParties, "Polmarc's Party");
            var other = new FakeParty(clan.ClanParties, "Gudra's Party");
            clan.ClanParties.Parties.Add(main);
            clan.ClanParties.Parties.Add(other);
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

        [Fact]
        public void RoleRowsReadTheHolderAndEffects_AndAnUnassignedRoleSaysWhoCoversIt()
        {
            var (clan, _, _, _, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Assert.Equal(
                "Surgeon: not assigned, Polmarc by default, +1% healing rate",
                source.TextAt(IndexOf(source, "Surgeon")));
            Assert.Equal(
                "Scout: Ellea, +6% spotting range, +2 track detection",
                source.TextAt(IndexOf(source, "Scout")));
        }

        [Fact]
        public void SpaceOnARoleRow_SelectsItsPartyFirst_ThenOpensTheGameCandidates()
        {
            var (clan, main, _, surgeon, _) = PartyClan();
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            source.ActivateAt(IndexOf(source, "Surgeon"));

            Assert.Equal(1, surgeon.Toggles);
            Assert.Same(main, surgeon.SelectedAtToggle);
        }

        [Fact]
        public void ADisabledRoleRowSpeaksTheGameReason_AndLeftRightPointToSpace()
        {
            var (clan, _, _, surgeon, scout) = PartyClan();
            surgeon.IsEnabled = false;
            surgeon.DisabledHint.HintText = "This role cannot be assigned right now.";
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            int surgeonRow = IndexOf(source, "Surgeon");
            Assert.True(source.IsDisabledAt(surgeonRow));
            Assert.Equal("This role cannot be assigned right now.", source.DisabledReasonAt!(surgeonRow));
            Assert.Equal("This role cannot be assigned right now.", source.AdjustAt!(surgeonRow, 1));
            Assert.Equal("Space opens the candidates for this role.", source.AdjustAt!(IndexOf(source, "Scout"), -1));
            Assert.Equal(0, scout.Toggles);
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
            Assert.Null(source.ActivationRefusalAt!(IndexOf(source, "Surgeon")));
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

        /// <summary>
        /// v1.5.7 sets a member's LocationText to the same text as CurrentActionText
        /// (ClanLordItemVM.RefreshValues), which read "In your party, In your party".
        /// </summary>
        [Fact]
        public void AMemberDetailSaidTwiceIsSpokenOnce()
        {
            var clan = new FakeClan();
            var gudra = new FakeLord(clan.ClanMembers, "Gudra")
            {
                LocationText = "In your party",
                CurrentActionText = "In your party",
                RelationToMainHeroText = "Companion of Polmarc",
            };
            clan.ClanMembers.Companions.Add(gudra);
            ListSource source = KnownScreens.CreateClanSource(clan, _log)!;

            Assert.Equal("Gudra, In your party, Companion of Polmarc", source.TextAt(IndexOf(source, "Gudra")));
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

            Assert.Equal(3, source.Count());
            Assert.Equal("No Assignee", source.TextAt(0));
            Assert.Equal(
                "Gudra the Shieldmaiden, Medicine 62, selected. Effects: +6% healing rate, +2 prisoner morale. Perks: No perks",
                source.TextAt(1));
            Assert.Equal("Polmarc, Medicine 4. No relevant perks/effects", source.TextAt(2));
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

            Assert.True(source.IsDisabledAt(0));
            Assert.Equal("This hero is not available right now.", source.DisabledReasonAt!(0));
            Assert.Equal("Brewery", source.TextAt(1));
            source.ActivateAt(1);
            Assert.Equal(1, workshop.Selections);
            Assert.Equal("Brewery, selected", source.TextAt(1));
        }
    }
}
