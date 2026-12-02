## Round 88: the game updated to v1.5.7 — impact assessment and compatibility fixes (2026-11-23, 749 tests, deployed; awaiting field test)

Since round 87 the game had updated itself from v1.4.8 (changeset 119303) to **v1.5.7, changeset 125802** (installed 2026-11-22; no 1.4.9 shipped). The user asked what changed and what it means for the mod. BUTR's `Bannerlord.ReferenceAssemblies` 1.5.7.125802 (stable) was already on NuGet, so the compile pin moved first (`Directory.Build.props`). The FastMode reference package has no 1.5.7 version: the FastMode module is gone, and its switch now lives in the new advanced starting options. This build no longer runs on v1.4.8 (the changed `GetDescriptionText` signature alone would fail to bind there).

**Method (repeat it on the next update; the scripts lived only in the session scratchpad)**:
1. MetadataLoadContext dumps of every type and member of the old and new reference assemblies, diffed.
2. A cross-reference of the diff against every identifier-like string literal in our source, because reflection reads are invisible to the compiler.
3. A global "this name exists nowhere in 1.5.7" check.
4. A path resolver over the dump (a member counts on the type, its bases or any subtype, and dotted paths walk through member types) for every member the hand-built list sources read.
5. The contract test for every declared name.
6. ilspycmd decompiles of the 1.5.7 SandBox, StoryMode, CampaignSystem and MountAndBlade view-model, view and Gauntlet assemblies, for behavior.
7. A scan of every hotkey category for our keys.
8. A UTF-16 search of every game DLL to find who polls a newly bound key (compiled string literals are UTF-16, so a plain-text grep finds only declarations).

Lesson: a regex bug in my own literal scanner (it skipped every string containing a lowercase n) hid two breaks for one pass. Prove a checker finds a known hit before trusting its clean result.

**Compile breaks (8), fixed**:
- `IFocusable` and `UsableMachine.GetDescriptionText` gained the requesting agent, as `GetDescriptionText(WeakGameEntity, Agent)`; the game's focus information provider passes the player. The seven call sites in the chair, passage, training-field and interactables sources and in the mission behavior now pass the player too.
- `Hideout.IsSpotted` is gone. The Hideouts travel category now gates on `Settlement.IsVisible` alone, which is exactly when the 1.5.7 nameplate shows a hideout (`SettlementNameplateVM`).

**Reflection breaks inside hand-built sources, fixed** (the contract test only checks declared names, so it cannot see these):
- **Clan party roles.** 1.5.7 removed `ClanRoleItemVM.Members` and the per-candidate `ExecuteAssignHeroToRole`. `EffectiveOwner` is now the `ClanPartyMemberItemVM` itself (read as `EffectiveOwner.Name`), and `RelevantSkillValue` went with the old member VM.
  - Roles are now assigned only through the clan card popup. The role row's button runs `ExecuteToggleRoleSelection`, which calls `ClanPartiesVM.OnShowChangeRolePopup`.
  - The popup's candidates belong to the parties tab's SELECTED party: "No Assignee" first, then each hero with the role's skill badge and an Effects and Perks card.
  - Space on a role row now selects its party, then opens that popup; the existing activation-popup mechanic pushes it.
  - Left/Right on a role row says "Space opens the candidates for this role.", or the game's disabled reason.
  - An unassigned role reads "Surgeon: not assigned, Polmarc by default". The sighted row shows the party leader's portrait dimmed under a crown, whose hover reads "Party leader is default for unassigned roles".
- **Map incidents.** `MapIncidentOptionVM.Hint` changed from a string to a `MapIncidentHintVM` tree: bulleted `Text`, `ChanceText` beside select branches, and `ChildHints`.
  - New pure `Services.IncidentHintWords` reads the tree in the panel's own order: top-level outcomes as sentences, nested ones as comma lists, for example "One of the following happens: 70%: Nothing happens, 30%: Lose 5 health".
  - `KnownScreens.CreateIncidentSource` replaces the declarative list.
  - The sighted panel shows the hovered option's tree, so reading it while browsing is parity.
- **Character-sheet traits.** `EncyclopediaTraitItemVM.Hint` changed from a HintViewModel to a delegate tooltip (`CampaignUIHelper.GetTraitEffectTooltip`: the level name, the description, then each effect with its bonus). It is read through `TooltipReader.ReadBasicTooltip`, so trait rows now include the effects.

**Behavior changes and old bugs the assessment surfaced, fixed**:
- **Clan actions act on the tab's CURRENT selection**, not on the row whose button is pressed.
  - Talk reads `CurrentSelectedMember` (`ClanMembersVM.OnTalkWithMember`). The leader and role popups read `CurrentSelectedParty`. Send Members reads `CurrentSelectedFief`.
  - Space now selects the row first, as the sighted click does, through the game's own selection methods (`OnCharacterSelect`, `OnPartySelection`, `OnSettlementSelection`). Their only side effect is the selection (decompile-verified).
  - Workshops and alleys act on themselves and need no selection.
  - Whether 1.4.8 behaved the same can no longer be checked; the field never exercised talking to a member who was not selected.
- **Special-action cards read blank.** The "No Assignee", "Disband Party", "Abandon Alley" and "No governor" cards keep their label in `SpecialAction` while `Title` stays empty (the second `ClanCardSelectionItemInfo` constructor), so the old declarative reader spoke them as empty rows. The card popup now reads through `CreateClanCardSource`: the title or special action, the skill badge ("Medicine 62"), the selection, then the card's properties, plus each disabled card's reason.
- **The map click's raft gate never worked.** Round 85 read `IsInRaftState` from the map SCREEN, which never had that member, so the read logged a warning and returned false. The 1.5.7 click ignores open terrain only while `MobileParty.MainParty.IsInNavalAutoTravel`, and the adapter now mirrors exactly that.

**The new screen: the campaign start screen.**
- **What it is**: `SandBox.ViewModelCollection.CampaignStartingOptions.CampaignStartingOptionsVM`, movie 'CampaignStartingOptionsScreen', a focus-taking GlobalLayer. Sandbox on the main menu opens it before character creation (`SandBoxViewSubModule.StartGame`), and it reopens at the main menu when a cached option set has changes.
- **Why it was urgent**: unregistered, it was a silent wall. Neither start is chosen at first, so the view's own Enter does nothing until one is picked.
- **Registered as "Campaign start"** (55 registrations now).
- **Stage one** reads Default Start and Advanced Starting Options with their descriptions.
  - Space chooses one (`ExecuteSelectDefaultStart` or `ExecuteSelectAdvancedStart`).
  - The view's own Enter confirms: the default start begins the game, the advanced one opens the options. Escape cancels.
- **Stage two** lists the game's groups (General Options, Campaign Scenario, Player Start, Modifiers) and their visible options, read per `OptionType`:
  - 0, toggle.
  - 1, slider, stepping a tenth of its range, or one when discrete.
  - 2, selector, through the game's own next and previous, also reading the chosen item's composed description.
  - 3, number: the world seed. Space randomizes it, because the game's R randomizes only the mouse-hovered option.
  - Period reads an option's description; on a group's name it reads the game's summary of what that group changes.
- **NEW GENERIC MECHANIC**: `ScreenDescriptor.ReannounceRestartsScreen`. A declared change that swaps the whole screen re-announces as at attach, hint included, and restarts browsing at the top. TDD'd, and validated to require `ReannounceOnPropertyChange`.
- **Not narrated yet**: typing a seed.

**Verified unchanged**:
- **Harmony**: all four targets, including the achievement prefixes' parameter names.
- **Declared screen members**: all of them (the contract test against 1.5.7).
- **Hand-built reads**: every member the clan, incident, trait and start-screen code reads (the path resolver).
- **Modules**: the official set is Native, SandBoxCore, CustomBattle, SandBox, StoryMode, BirthAndDeath and Multiplayer; FastMode is gone. `run-bannerlord.ps1` and the setup program's load order need no change.
- **Keys**: 1.5.7 binds only one of our keys anew, H, as the scoreboard category's new `ToggleHud`. Only the Multiplayer module polls it (the UTF-16 search of every game DLL), so our single-player block key is untouched.
- **Travel speeds**: the speed model's forest penalty fell from 30 to 20 percent, and snowy weather rose from 10 to 12.5 percent. The map lookup reads the terrain constants live, so only the docs changed.

**Found in the update, not built (follow-up candidates)**:
- Siege deployment in the order of battle.
- Battle sites and wreckages on the map, a possible travel category.
- New clan party controls: raid, donate, join army, fleet toggles.
- Blood feud notifications.
- Ferry and mooring menus; game menus already narrate generically.
- The order transfer popup.
- The 1.5.4 patch notes say the encyclopedia can now open over a map incident, while our incident context holds StackPriority 30. Recorded as a watch item.
- Parley moved to Ctrl+Click in the game.
- A new achievement disqualifier for advanced starts; our switch leaves it to the game.
- The kingdom and clan screens now reopen on their last tab; our category rows read the live tab, so nothing breaks.

**Parity flags raised with the user this round**:
- The role rows keep speaking the role's effects (rounds 55 and 62), but the 1.5.7 sighted row no longer shows them; they appear on the candidate cards instead.
- "not assigned, Polmarc by default" renders the crown icon in words.
- "Campaign start" is our screen name; the first stage has no on-screen title.

